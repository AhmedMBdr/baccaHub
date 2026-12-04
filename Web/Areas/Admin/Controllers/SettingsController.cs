using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.DAL.Context;
using Web.DAL.Entites;
using Web.ViewModel.Admin;

namespace Web.Areas.Admin.Controllers;

public sealed class SettingsController : AdminControllerBase
{
    private readonly EcommerceDbContext _context;
    private readonly ILogger<SettingsController> _logger;

    public SettingsController(EcommerceDbContext context, ILogger<SettingsController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken = default)
    {
        var settings = await _context.PlatformSettings.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == 1, cancellationToken);
        return settings is null ? NotFound() : View(ToViewModel(settings));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(PlatformSettingsEditViewModel model, CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var settings = await _context.PlatformSettings
            .SingleOrDefaultAsync(item => item.Id == 1, cancellationToken);
        if (settings is null)
        {
            return NotFound();
        }

        settings.DefaultCommissionPercentage = model.DefaultCommissionPercentage;
        settings.MinimumPayoutAmount = model.MinimumPayoutAmount;
        settings.InstaPayAddress = model.InstaPayAddress.Trim();
        settings.InstaPayAccountName = model.InstaPayAccountName.Trim();
        settings.UpdatedAt = DateTime.UtcNow;
        settings.UpdatedByAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Platform settings update failed.");
            ModelState.AddModelError(string.Empty, "تعذر حفظ الإعدادات الآن.");
            return View(model);
        }

        TempData["SuccessMessage"] = "تم حفظ إعدادات المنصة.";
        return RedirectToAction(nameof(Index));
    }

    private static PlatformSettingsEditViewModel ToViewModel(PlatformSetting settings)
    {
        return new PlatformSettingsEditViewModel
        {
            DefaultCommissionPercentage = settings.DefaultCommissionPercentage,
            MinimumPayoutAmount = settings.MinimumPayoutAmount,
            InstaPayAddress = settings.InstaPayAddress,
            InstaPayAccountName = settings.InstaPayAccountName
        };
    }
}
