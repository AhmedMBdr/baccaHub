using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entities;

namespace Web.BLL.ServicesImplement;

public sealed class CouponService : ICouponService
{
    private readonly AppDbContext _context;
    private readonly ILogger<CouponService> _logger;

    public CouponService(AppDbContext context, ILogger<CouponService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SelectListItem>> GetCoursesForCouponDropdownAsync(
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<SelectListItem>();
        }

        var courses = _context.Courses.AsNoTracking();

        if (!isAdmin)
        {
            courses = courses.Where(course => course.InstructorId == userId);
        }

        return await courses
            .OrderBy(course => course.Title)
            .Select(course => new SelectListItem(course.Title, course.CourseId.ToString()))
            .Take(isAdmin ? 200 : 100)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CouponDto>> GetForUserAsync(
        string userId,
        bool isAdmin,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<CouponDto>();
        }

        var coupons = _context.Coupons.AsNoTracking();
        if (!isAdmin)
        {
            coupons = coupons.Where(coupon => coupon.CreatedByUserId == userId);
        }

        return await coupons
            .OrderByDescending(coupon => coupon.CouponId)
            .Select(coupon => new CouponDto(
                coupon.CouponId,
                coupon.Code,
                coupon.DiscountPercentage,
                coupon.CourseId,
                coupon.Course == null ? null : coupon.Course.Title,
                coupon.MaxUses,
                coupon.UsedCount,
                coupon.ExpiresAt,
                coupon.IsActive))
            .Take(100)
            .ToListAsync(cancellationToken);
    }

    public async Task<OperationResult> CreateAsync(
        string userId,
        bool isAdmin,
        CouponCreateDto coupon,
        CancellationToken cancellationToken = default)
    {
        var code = coupon.Code?.Trim().ToUpperInvariant() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(userId) ||
            code.Length is < 3 or > 30 ||
            !code.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_') ||
            coupon.DiscountPercentage is < 1m or > 100m ||
            coupon.MaxUses <= 0 ||
            coupon.ExpiresAt <= DateTime.UtcNow ||
            (!isAdmin && coupon.CourseId is null))
        {
            return new OperationResult(false, "بيانات الكوبون غير صالحة.");
        }

        if (coupon.CourseId is int courseId &&
            !await _context.Courses.AsNoTracking().AnyAsync(course =>
                course.CourseId == courseId &&
                (isAdmin || course.InstructorId == userId), cancellationToken))
        {
            return new OperationResult(false, "لا تملك صلاحية إنشاء كوبون لهذا الكورس.");
        }

        _context.Coupons.Add(new Coupon
        {
            Code = code,
            DiscountPercentage = coupon.DiscountPercentage,
            CourseId = coupon.CourseId,
            CreatedByUserId = userId,
            MaxUses = coupon.MaxUses,
            ExpiresAt = DateTime.SpecifyKind(coupon.ExpiresAt, DateTimeKind.Utc),
            IsActive = true
        });

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Coupon creation failed for user {UserId}.", userId);
            return new OperationResult(false, "تعذر إنشاء الكوبون. تحقق من أن الرمز غير مستخدم.");
        }
    }

    public async Task<OperationResult> DeactivateAsync(
        string userId,
        bool isAdmin,
        int couponId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return new OperationResult(false, "تعذر تحديد الحساب.");
        }

        var coupon = await _context.Coupons.SingleOrDefaultAsync(item =>
            item.CouponId == couponId &&
            (isAdmin || item.CreatedByUserId == userId), cancellationToken);
        if (coupon is null)
        {
            return new OperationResult(false, "الكوبون غير موجود.");
        }

        if (!coupon.IsActive)
        {
            return new OperationResult(true, null);
        }

        coupon.IsActive = false;
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Coupon deactivation failed for coupon {CouponId}.", couponId);
            return new OperationResult(false, "تعذر إيقاف الكوبون الآن.");
        }
    }
}
