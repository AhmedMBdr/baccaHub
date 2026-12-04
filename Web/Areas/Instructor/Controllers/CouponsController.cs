using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Web.BLL;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.ViewModel.Coupons;

namespace Web.Areas.Instructor.Controllers;

public sealed class CouponsController : InstructorControllerBase
{
    private readonly ICouponService _couponService;
    private readonly EcommerceDbContext _context;

    public CouponsController(ICouponService couponService, EcommerceDbContext context)
    {
        _couponService = couponService;
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        return View(await _couponService.GetForUserAsync(instructorId, false, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new CouponFormViewModel { ExpiresAt = DateTime.UtcNow.AddDays(7) };
        await PopulateCoursesAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CouponFormViewModel model, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        if (model.CourseId is null)
        {
            ModelState.AddModelError(nameof(model.CourseId), "اختر الكورس.");
        }

        if (!ModelState.IsValid)
        {
            await PopulateCoursesAsync(model, cancellationToken);
            return View(model);
        }

        var result = await _couponService.CreateAsync(instructorId, false, ToDto(model), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر إنشاء الكوبون.");
            await PopulateCoursesAsync(model, cancellationToken);
            return View(model);
        }

        TempData["SuccessMessage"] = "تم إنشاء الكوبون.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var result = await _couponService.DeactivateAsync(instructorId, false, id, cancellationToken);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "تم إيقاف الكوبون." : result.Error ?? "تعذر إيقاف الكوبون.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCoursesAsync(CouponFormViewModel model, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return;
        model.Courses = await _context.Courses.AsNoTracking()
            .Where(course => course.InstructorId == instructorId)
            .OrderBy(course => course.Title)
            .Select(course => new SelectListItem(course.Title, course.CourseId.ToString()))
            .Take(100)
            .ToListAsync(cancellationToken);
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
