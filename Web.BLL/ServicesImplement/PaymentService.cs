using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Web.BLL.DTOs;
using Web.BLL.Options;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement;

public sealed class PaymentService : IPaymentService
{
    private const string ReceiptDirectory = "App_Data/PaymentProofs/";
    private readonly AppDbContext _context;
    private readonly IEnrollmentService _enrollmentService;
    private readonly ILogger<PaymentService> _logger;
    private readonly INotificationService? _notificationService;
    private readonly bool _allowSimulatedPayments;

    public PaymentService(
        AppDbContext context,
        IEnrollmentService enrollmentService,
        ILogger<PaymentService> logger,
        IOptions<PaymentOptions> options,
        INotificationService? notificationService = null)
    {
        _context = context;
        _enrollmentService = enrollmentService;
        _logger = logger;
        _notificationService = notificationService;
        _allowSimulatedPayments = options.Value.AllowSimulatedPayments;
    }

    public async Task<CourseCheckoutDto?> GetCheckoutAsync(
        string userId,
        int courseId,
        string? couponCode,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        var quote = await GetQuoteAsync(courseId, couponCode, cancellationToken);
        if (quote is null || await _enrollmentService.IsEnrolledAsync(userId, courseId, cancellationToken))
        {
            return null;
        }

        var settings = await _context.PlatformSettings.AsNoTracking()
            .SingleOrDefaultAsync(setting => setting.Id == 1, cancellationToken);
        if (settings is null)
        {
            return null;
        }

        return new CourseCheckoutDto(
            quote.CourseId,
            quote.CourseTitle,
            quote.OriginalPrice,
            quote.DiscountAmount,
            quote.AmountDue,
            quote.CouponCode,
            quote.CouponError,
            settings.InstaPayAddress,
            settings.InstaPayAccountName);
    }

    public async Task<OperationResult> CompleteSimulatedPaymentAsync(
        string userId,
        int courseId,
        string paymentMethod,
        string? couponCode,
        CancellationToken cancellationToken = default)
    {
        if (!_allowSimulatedPayments)
        {
            return new OperationResult(false, "Simulated payments are not allowed.");
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            return new OperationResult(false, "تعذر تحديد حساب الطالب.");
        }

        if (paymentMethod != PaymentMethods.BankCard && paymentMethod != PaymentMethods.VodafoneCash)
        {
            return new OperationResult(false, "طريقة الدفع غير مدعومة.");
        }

        var quote = await GetQuoteAsync(courseId, couponCode, cancellationToken);
        if (quote is null)
        {
            return new OperationResult(false, "الكورس غير متاح للدفع.");
        }

        if (quote.CouponError is not null)
        {
            return new OperationResult(false, quote.CouponError);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        if (await _enrollmentService.IsEnrolledAsync(userId, courseId, cancellationToken) ||
            await HasUnresolvedPaymentAsync(userId, courseId, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return new OperationResult(false, "لديك اشتراك أو طلب دفع قائم لهذا الكورس.");
        }

        if (!await ClaimCouponAsync(quote, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return new OperationResult(false, "انتهت صلاحية الكوبون أو اكتمل عدد استخداماته.");
        }

        var feeAmount = decimal.Round(quote.AmountDue * quote.FeePercentage / 100m, 2, MidpointRounding.AwayFromZero);
        _context.Payments.Add(new Payment
        {
            UserId = userId,
            CourseId = courseId,
            Amount = quote.AmountDue,
            PaymentMethod = paymentMethod,
            Status = PaymentStatuses.Completed,
            TransactionId = $"SIM-{Guid.NewGuid():N}",
            PaymentDate = DateTime.UtcNow,
            OriginalCoursePrice = quote.OriginalPrice,
            DiscountAmount = quote.DiscountAmount,
            CouponId = quote.CouponId,
            PlatformFeePercentage = quote.FeePercentage,
            PlatformFeeAmount = feeAmount,
            InstructorNetAmount = quote.AmountDue - feeAmount
        });

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            var enrollment = await _enrollmentService.EnrollAsync(userId, courseId, cancellationToken);
            if (!enrollment.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);
                return enrollment;
            }

            await transaction.CommitAsync(cancellationToken);
            return new OperationResult(true, null);
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "Simulated payment failed for user {UserId} and course {CourseId}.", userId, courseId);
            return new OperationResult(false, "تعذر إتمام الدفع الآن. حاول مرة أخرى.");
        }
    }

    public async Task<OperationResult> SubmitInstaPayPaymentAsync(
        string userId,
        int courseId,
        string? couponCode,
        string referenceNumber,
        string proofImagePath,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return new OperationResult(false, "تعذر تحديد حساب الطالب.");
        }

        if (string.IsNullOrWhiteSpace(referenceNumber) || referenceNumber.Length > 100)
        {
            return new OperationResult(false, "أدخل رقم مرجع صحيحًا.");
        }

        if (string.IsNullOrWhiteSpace(proofImagePath) || !IsPaymentProofPath(proofImagePath))
        {
            return new OperationResult(false, "ملف الإيصال غير صالح.");
        }

        var quote = await GetQuoteAsync(courseId, couponCode, cancellationToken);
        if (quote is null || quote.AmountDue <= 0m)
        {
            return new OperationResult(false, "الكورس غير متاح للتحويل بهذه الطريقة.");
        }

        if (quote.CouponError is not null)
        {
            return new OperationResult(false, quote.CouponError);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        if (await _enrollmentService.IsEnrolledAsync(userId, courseId, cancellationToken) ||
            await HasUnresolvedPaymentAsync(userId, courseId, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return new OperationResult(false, "لديك اشتراك أو طلب دفع قائم لهذا الكورس.");
        }

        if (!await ClaimCouponAsync(quote, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return new OperationResult(false, "انتهت صلاحية الكوبون أو اكتمل عدد استخداماته.");
        }

        var feeAmount = decimal.Round(quote.AmountDue * quote.FeePercentage / 100m, 2, MidpointRounding.AwayFromZero);
        _context.Payments.Add(new Payment
        {
            UserId = userId,
            CourseId = courseId,
            Amount = quote.AmountDue,
            PaymentMethod = PaymentMethods.InstaPay,
            Status = PaymentStatuses.PendingVerification,
            PaymentDate = DateTime.UtcNow,
            OriginalCoursePrice = quote.OriginalPrice,
            DiscountAmount = quote.DiscountAmount,
            CouponId = quote.CouponId,
            PlatformFeePercentage = quote.FeePercentage,
            PlatformFeeAmount = feeAmount,
            InstructorNetAmount = quote.AmountDue - feeAmount,
            ReferenceNumber = referenceNumber.Trim(),
            ProofImagePath = proofImagePath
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
            _logger.LogError(exception, "InstaPay submission failed for user {UserId} and course {CourseId}.", userId, courseId);
            return new OperationResult(false, "تعذر إرسال إثبات الدفع الآن.");
        }
    }

    public async Task<IReadOnlyList<AdminPaymentDto>> GetPendingInstaPayAsync(CancellationToken cancellationToken = default)
    {
        return await (
                from payment in _context.Payments.AsNoTracking()
                join course in _context.Courses.AsNoTracking() on payment.CourseId equals course.CourseId
                join user in _context.Users.AsNoTracking() on payment.UserId equals user.Id
                where payment.PaymentMethod == PaymentMethods.InstaPay &&
                      payment.Status == PaymentStatuses.PendingVerification
                orderby payment.PaymentDate
                select new AdminPaymentDto(
                    payment.PaymentId,
                    user.FullName,
                    course.Title,
                    payment.Amount,
                    payment.PaymentMethod,
                    payment.Status,
                    payment.PaymentDate,
                    payment.ReferenceNumber,
                    payment.ProofImagePath))
            .Take(100)
            .ToListAsync(cancellationToken);
    }

    public Task<string?> GetInstaPayReceiptPathAsync(int paymentId, CancellationToken cancellationToken = default)
    {
        return _context.Payments.AsNoTracking()
            .Where(payment => payment.PaymentId == paymentId &&
                              payment.PaymentMethod == PaymentMethods.InstaPay &&
                              payment.ProofImagePath != null)
            .Select(payment => payment.ProofImagePath)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<OperationResult> ReviewInstaPayAsync(
        string adminId,
        int paymentId,
        bool approve,
        string? notes,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(adminId))
        {
            return new OperationResult(false, "تعذر تحديد حساب المسؤول.");
        }

        if (notes?.Length > 500)
        {
            return new OperationResult(false, "الملاحظات يجب ألا تتجاوز 500 حرف.");
        }

        await using var transaction = await _context.Database.BeginTransactionAsync(
            IsolationLevel.Serializable, cancellationToken);
        var payment = await _context.Payments.SingleOrDefaultAsync(item =>
            item.PaymentId == paymentId &&
            item.PaymentMethod == PaymentMethods.InstaPay &&
            item.Status == PaymentStatuses.PendingVerification, cancellationToken);
        if (payment is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return new OperationResult(false, "طلب الدفع غير موجود أو تمت مراجعته بالفعل.");
        }

        payment.Status = approve ? PaymentStatuses.Completed : PaymentStatuses.Rejected;
        payment.VerifiedAt = DateTime.UtcNow;
        payment.AdminNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            if (approve)
            {
                var enrollment = await _enrollmentService.EnrollAsync(payment.UserId, payment.CourseId, cancellationToken);
                if (!enrollment.Succeeded)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    return enrollment;
                }
            }
            else if (payment.CouponId is int couponId)
            {
                var releasedUses = await _context.Coupons
                    .Where(coupon => coupon.CouponId == couponId && coupon.UsedCount > 0)
                    .ExecuteUpdateAsync(
                        update => update.SetProperty(coupon => coupon.UsedCount, coupon => coupon.UsedCount - 1),
                        cancellationToken);
                if (releasedUses != 1)
                {
                    await transaction.RollbackAsync(cancellationToken);
                    _logger.LogError(
                        "Could not release coupon {CouponId} after rejecting payment {PaymentId}.",
                        couponId,
                        paymentId);
                    return new OperationResult(false, "تعذر تحرير استخدام الكوبون بعد رفض الدفع.");
                }
            }

            if (_notificationService is not null)
            {
                await _notificationService.CreateAsync(
                    payment.UserId,
                    approve ? "تم اعتماد الدفع" : "تم رفض الدفع",
                    approve
                        ? "تم اعتماد إيصال الدفع وتفعيل اشتراكك في الكورس."
                        : $"تم رفض إيصال الدفع. {payment.AdminNotes}".Trim(),
                    approve ? "/Dashboard" : "/Contact",
                    cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return new OperationResult(true, null);
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            _logger.LogError(exception, "InstaPay review failed for payment {PaymentId} by admin {AdminId}.", paymentId, adminId);
            return new OperationResult(false, "تعذر حفظ قرار مراجعة الدفع.");
        }
    }

    private async Task<PaymentQuote?> GetQuoteAsync(int courseId, string? couponCode, CancellationToken cancellationToken)
    {
        var course = await _context.Courses.AsNoTracking()
            .Where(item => item.CourseId == courseId &&
                           item.IsPublished &&
                           item.ApprovalStatus == ContentApprovalStatus.Approved)
            .Select(item => new
            {
                item.CourseId,
                item.Title,
                item.Price,
                item.DiscountPrice
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (course is null || course.Price <= 0m)
        {
            return null;
        }

        var settings = await _context.PlatformSettings.AsNoTracking()
            .SingleOrDefaultAsync(setting => setting.Id == 1, cancellationToken);
        if (settings is null)
        {
            return null;
        }

        var effectivePrice = course.DiscountPrice is > 0m && course.DiscountPrice < course.Price
            ? course.DiscountPrice.Value
            : course.Price;
        var amountDue = effectivePrice;
        var discountAmount = course.Price - effectivePrice;
        var normalizedCode = couponCode?.Trim().ToUpperInvariant();
        int? couponId = null;
        string? couponError = null;

        if (!string.IsNullOrEmpty(normalizedCode))
        {
            var now = DateTime.UtcNow;
            var coupon = await _context.Coupons.AsNoTracking()
                .Where(item => item.Code == normalizedCode &&
                               item.IsActive &&
                               item.ExpiresAt > now &&
                               item.UsedCount < item.MaxUses &&
                               (item.CourseId == null || item.CourseId == courseId))
                .Select(item => new { item.CouponId, item.DiscountPercentage })
                .SingleOrDefaultAsync(cancellationToken);
            if (coupon is null)
            {
                couponError = "الكوبون غير صالح أو منتهي الصلاحية.";
            }
            else
            {
                couponId = coupon.CouponId;
                var couponDiscount = decimal.Round(effectivePrice * coupon.DiscountPercentage / 100m, 2, MidpointRounding.AwayFromZero);
                amountDue -= couponDiscount;
                discountAmount += couponDiscount;
            }
        }

        return new PaymentQuote(
            course.CourseId,
            course.Title,
            course.Price,
            discountAmount,
            amountDue,
            couponId,
            normalizedCode,
            couponError,
            settings.DefaultCommissionPercentage);
    }

    private async Task<bool> ClaimCouponAsync(PaymentQuote quote, CancellationToken cancellationToken)
    {
        if (quote.CouponId is null)
        {
            return true;
        }

        var now = DateTime.UtcNow;
        var affected = await _context.Coupons
            .Where(coupon => coupon.CouponId == quote.CouponId &&
                             coupon.IsActive &&
                             coupon.ExpiresAt > now &&
                             coupon.UsedCount < coupon.MaxUses &&
                             (coupon.CourseId == null || coupon.CourseId == quote.CourseId))
            .ExecuteUpdateAsync(update => update.SetProperty(coupon => coupon.UsedCount, coupon => coupon.UsedCount + 1), cancellationToken);
        return affected == 1;
    }

    private Task<bool> HasUnresolvedPaymentAsync(
        string userId,
        int courseId,
        CancellationToken cancellationToken)
    {
        return _context.Payments.AsNoTracking().AnyAsync(payment =>
            payment.UserId == userId &&
            payment.CourseId == courseId &&
            (payment.Status == PaymentStatuses.Completed ||
             payment.Status == PaymentStatuses.PendingVerification), cancellationToken);
    }

    private static bool IsPaymentProofPath(string proofImagePath)
    {
        if (!proofImagePath.StartsWith(ReceiptDirectory, StringComparison.Ordinal) ||
            proofImagePath.Length <= ReceiptDirectory.Length)
        {
            return false;
        }

        var fileName = proofImagePath[ReceiptDirectory.Length..];
        var extension = Path.GetExtension(fileName);
        return Path.GetFileName(proofImagePath) == fileName &&
               fileName.Length <= 100 &&
               (extension.Equals(".png", StringComparison.OrdinalIgnoreCase) ||
                extension.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
                extension.Equals(".jpeg", StringComparison.OrdinalIgnoreCase));
    }

    private sealed record PaymentQuote(
        int CourseId,
        string CourseTitle,
        decimal OriginalPrice,
        decimal DiscountAmount,
        decimal AmountDue,
        int? CouponId,
        string? CouponCode,
        string? CouponError,
        decimal FeePercentage);
}
