using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entities;

namespace Web.BLL.ServicesImplement;

public sealed class PlatformSettingService : IPlatformSettingService
{
    private readonly AppDbContext _context;
    private readonly ILogger<PlatformSettingService> _logger;

    public PlatformSettingService(AppDbContext context, ILogger<PlatformSettingService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PlatformSettingDto?> GetAsync(CancellationToken cancellationToken = default)
    {
        var settings = await _context.PlatformSettings.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == 1, cancellationToken);
        if (settings is null)
        {
            return null;
        }

        return new PlatformSettingDto(
            settings.DefaultCommissionPercentage,
            settings.MinimumPayoutAmount,
            settings.InstaPayAddress,
            settings.InstaPayAccountName,
            settings.UpdatedAt,
            settings.UpdatedByAdminId);
    }

    public async Task<OperationResult> UpdateAsync(string adminId, PlatformSettingUpdateDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(adminId))
        {
            return new OperationResult(false, "تعذر تحديد حساب المسؤول.");
        }

        var settings = await _context.PlatformSettings
            .SingleOrDefaultAsync(item => item.Id == 1, cancellationToken);
        if (settings is null)
        {
            return new OperationResult(false, "تعذر حفظ الإعدادات الآن.");
        }

        settings.DefaultCommissionPercentage = dto.DefaultCommissionPercentage;
        settings.MinimumPayoutAmount = dto.MinimumPayoutAmount;
        settings.InstaPayAddress = dto.InstaPayAddress.Trim();
        settings.InstaPayAccountName = dto.InstaPayAccountName.Trim();
        settings.UpdatedAt = DateTime.UtcNow;
        settings.UpdatedByAdminId = adminId;

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Platform settings update failed.");
            return new OperationResult(false, "تعذر حفظ الإعدادات الآن.");
        }
    }
}