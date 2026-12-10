using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement;

public sealed class PayoutService : IPayoutService
{
    private static readonly string[] SupportedMethods = ["InstaPay", "Vodafone Cash", "Bank Transfer"];
    private readonly AppDbContext _context;
    private readonly ILogger<PayoutService> _logger;
    private readonly INotificationService? _notificationService;

    public PayoutService(
        AppDbContext context,
        ILogger<PayoutService> logger,
        INotificationService? notificationService = null)
    {
        _context = context;
        _logger = logger;
        _notificationService = notificationService;
    }

    public async Task<InstructorEarningsDto?> GetEarningsAsync(
        string instructorId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(instructorId))
        {
            return null;
        }

        var totals = await (
                from payment in _context.Payments.AsNoTracking()
                join course in _context.Courses.AsNoTracking() on payment.CourseId equals course.CourseId
                where course.InstructorId == instructorId && payment.Status == PaymentStatuses.Completed
                group payment by course.InstructorId into payments
                select new
                {
                    Gross = payments.Sum(payment => payment.Amount),
                    Commission = payments.Sum(payment => payment.PlatformFeeAmount),
                    Net = payments.Sum(payment => payment.InstructorNetAmount)
                })
            .SingleOrDefaultAsync(cancellationToken);

        var reserved = await _context.PayoutRequests.AsNoTracking()
            .Where(request => request.InstructorId == instructorId &&
                              (request.Status == PayoutStatus.Pending || request.Status == PayoutStatus.Transferred))
            .SumAsync(request => (decimal?)request.Amount, cancellationToken) ?? 0m;
        var settings = await _context.PlatformSettings.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == 1, cancellationToken);
        if (settings is null)
        {
            return null;
        }

        var gross = totals?.Gross ?? 0m;
        var commission = totals?.Commission ?? 0m;
        var net = totals?.Net ?? 0m;
        var appliedCommissionPercentage = gross > 0m
            ? decimal.Round(commission / gross * 100m, 2, MidpointRounding.AwayFromZero)
            : settings.DefaultCommissionPercentage;
        return new InstructorEarningsDto(
            gross,
            commission,
            net,
            reserved,
            Math.Max(0m, net - reserved),
            appliedCommissionPercentage,
            settings.MinimumPayoutAmount);
    }

    public async Task<IReadOnlyList<PayoutRequestDto>> GetForInstructorAsync(
        string instructorId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(instructorId))
        {
            return Array.Empty<PayoutRequestDto>();
        }

        return await _context.PayoutRequests.AsNoTracking()
            .Where(request => request.InstructorId == instructorId)
            .OrderByDescending(request => request.RequestedAt)
            .Select(ToDto())
            .Take(50)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PayoutRequestDto>> GetPendingAsync(CancellationToken cancellationToken = default)
    {
        return await (
                from request in _context.PayoutRequests.AsNoTracking()
                join instructor in _context.Users.AsNoTracking() on request.InstructorId equals instructor.Id
                where request.Status == PayoutStatus.Pending
                orderby request.RequestedAt
                select new PayoutRequestDto(
                    request.PayoutRequestId,
                    request.InstructorId,
                    request.Amount,
                    request.PayoutMethod,
                    request.AccountDetails,
                    request.Status,
                    request.RequestedAt,
                    request.AdminTransactionRef,
                    request.AdminNotes,
                    instructor.FullName))
            .Take(100)
            .ToListAsync(cancellationToken);
    }

    public async Task<OperationResult> RequestAsync(
        string instructorId,
        decimal amount,
        string payoutMethod,
        string accountDetails,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(instructorId) ||
            amount <= 0m ||
            !SupportedMethods.Contains(payoutMethod, StringComparer.Ordinal) ||
            string.IsNullOrWhiteSpace(accountDetails) ||
            accountDetails.Length > 250)
        {
            return new OperationResult(false, "بيانات طلب السحب غير صالحة.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var earnings = await GetEarningsAsync(instructorId, cancellationToken);
        if (earnings is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new OperationResult(false, "تعذر تحميل رصيد المدرب.");
        }

        if (amount < earnings.MinimumPayoutAmount || amount > earnings.AvailableBalance)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new OperationResult(false, "المبلغ أقل من الحد الأدنى أو يتجاوز الرصيد المتاح.");
        }

        _context.PayoutRequests.Add(new PayoutRequest
        {
            InstructorId = instructorId,
            Amount = amount,
            PayoutMethod = payoutMethod,
            AccountDetails = accountDetails.Trim(),
            Status = PayoutStatus.Pending,
            RequestedAt = DateTime.UtcNow
        });

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new OperationResult(true, null);
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Payout request failed for instructor {InstructorId}.", instructorId);
            return new OperationResult(false, "تعذر إرسال طلب السحب الآن.");
        }
    }

    public async Task<OperationResult> MarkTransferredAsync(
        int payoutRequestId,
        string reference,
        string? notes,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reference) || reference.Length > 150 || notes?.Length > 500)
        {
            return new OperationResult(false, "رقم التحويل أو الملاحظات غير صالحة.");
        }

        var request = await _context.PayoutRequests.SingleOrDefaultAsync(item =>
            item.PayoutRequestId == payoutRequestId && item.Status == PayoutStatus.Pending, cancellationToken);
        if (request is null)
        {
            return new OperationResult(false, "طلب السحب غير موجود أو تمت معالجته بالفعل.");
        }

        request.Status = PayoutStatus.Transferred;
        request.AdminTransactionRef = reference.Trim();
        request.AdminNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        request.ProcessedAt = DateTime.UtcNow;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);

            if (_notificationService is not null)
            {
                await _notificationService.CreateAsync(
                    request.InstructorId,
                    "تم تحويل مستحقاتك",
                    $"تم تحويل مبلغ {request.Amount:N2} ج.م. رقم العملية: {request.AdminTransactionRef}",
                    "/Instructor/Earnings",
                    cancellationToken);
            }

            return new OperationResult(true, null);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Payout transfer update failed for request {PayoutRequestId}.", payoutRequestId);
            return new OperationResult(false, "تعذر حفظ حالة التحويل.");
        }
    }

    private static System.Linq.Expressions.Expression<Func<PayoutRequest, PayoutRequestDto>> ToDto()
    {
        return request => new PayoutRequestDto(
            request.PayoutRequestId,
            request.InstructorId,
            request.Amount,
            request.PayoutMethod,
            request.AccountDetails,
            request.Status,
            request.RequestedAt,
            request.AdminTransactionRef,
            request.AdminNotes);
    }
}
