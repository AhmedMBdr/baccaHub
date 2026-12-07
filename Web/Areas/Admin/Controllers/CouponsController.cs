using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel.Coupons;

namespace Web.Areas.Admin.Controllers;

public sealed class CouponsController : AdminControllerBase
{
    private readonly ICouponService _couponService;

    public CouponsController(ICouponService couponService)
    {
        _couponService = couponService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(adminId)) return Challenge();
        return View(await _couponService.GetForUserAsync(adminId, true, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(adminId)) return Challenge();
        var model = new CouponFormViewModel { ExpiresAt = DateTime.UtcNow.AddDays(7) };
        model.Courses = await _couponService.GetCoursesForCouponDropdownAsync(adminId, true, cancellationToken);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CouponFormViewModel model, CancellationToken cancellationToken)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(adminId)) return Challenge();
        if (!ModelState.IsValid)
        {
            model.Courses = await _couponService.GetCoursesForCouponDropdownAsync(adminId, true, cancellationToken);
            return View(model);
        }

        var result = await _couponService.CreateAsync(adminId, true, ToDto(model), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر إنشاء الكوبون.");
            model.Courses = await _couponService.GetCoursesForCouponDropdownAsync(adminId, true, cancellationToken);
            return View(model);
        }

        TempData["SuccessMessage"] = "تم إنشاء الكوبون.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(adminId)) return Challenge();
        var result = await _couponService.DeactivateAsync(adminId, true, id, cancellationToken);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "تم إيقاف الكوبون." : result.Error ?? "تعذر إيقاف الكوبون.";
        return RedirectToAction(nameof(Index));
    }

    private static CouponCreateDto ToDto(CouponFormViewModel model) => new()
    {
        Code = model.Code,
        DiscountPercentage = model.DiscountPercentage,
        CourseId = model.CourseId,
        MaxUses = model.MaxUses,
        ExpiresAt = model.ExpiresAt
    };
}
