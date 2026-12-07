using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel.Admin;

namespace Web.Areas.Admin.Controllers;

public sealed class SettingsController : AdminControllerBase
{
    private readonly IPlatformSettingService _platformSettingService;

    public SettingsController(IPlatformSettingService platformSettingService)
    {
        _platformSettingService = platformSettingService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var dto = await _platformSettingService.GetAsync(cancellationToken);
        return dto is null ? NotFound() : View(new PlatformSettingsEditViewModel
        {
            DefaultCommissionPercentage = dto.DefaultCommissionPercentage,
            MinimumPayoutAmount = dto.MinimumPayoutAmount,
            InstaPayAddress = dto.InstaPayAddress,
            InstaPayAccountName = dto.InstaPayAccountName
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(PlatformSettingsEditViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var updateDto = new PlatformSettingUpdateDto(
            model.DefaultCommissionPercentage,
            model.MinimumPayoutAmount,
            model.InstaPayAddress.Trim(),
            model.InstaPayAccountName.Trim());

        var result = await _platformSettingService.UpdateAsync(adminId, updateDto, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر حفظ الإعدادات الآن.");
            return View(model);
        }

        TempData["SuccessMessage"] = "تم حفظ إعدادات المنصة.";
        return RedirectToAction(nameof(Index));
    }
}
