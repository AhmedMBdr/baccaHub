using Microsoft.AspNetCore.Mvc.Rendering;
using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface ICouponService
{
    Task<IReadOnlyList<CouponDto>> GetForUserAsync(string userId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<OperationResult> CreateAsync(string userId, bool isAdmin, CouponCreateDto coupon, CancellationToken cancellationToken = default);
    Task<OperationResult> DeactivateAsync(string userId, bool isAdmin, int couponId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SelectListItem>> GetCoursesForCouponDropdownAsync(string userId, bool isAdmin, CancellationToken cancellationToken = default);
}
