using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel.Instructor;

namespace Web.Areas.Instructor.Controllers;

public sealed class SettingsController : InstructorControllerBase
{
    private readonly IInstructorProfileService _instructorProfileService;

    public SettingsController(IInstructorProfileService instructorProfileService)
    {
        _instructorProfileService = instructorProfileService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();

        var settings = await _instructorProfileService.GetSettingsAsync(instructorId, cancellationToken);
        if (settings is null) return NotFound();

        return View(new InstructorSettingsViewModel
        {
            InstructorId = instructorId,
            Headline = settings.Headline,
            Bio = settings.Bio,
            PortfolioUrl = settings.PortfolioUrl
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(InstructorSettingsViewModel model, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();

        model.InstructorId = instructorId;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await _instructorProfileService.UpdateSettingsAsync(
            instructorId,
            new UpdateInstructorSettingsDto(model.Headline, model.Bio, model.PortfolioUrl),
            cancellationToken);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر حفظ الإعدادات.");
            return View(model);
        }

        TempData["SuccessMessage"] = "تم حفظ إعدادات الملف الشخصي بنجاح.";
        return RedirectToAction(nameof(Index));
    }
}
