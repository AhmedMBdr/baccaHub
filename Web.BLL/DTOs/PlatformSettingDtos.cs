namespace Web.BLL.DTOs;

public sealed record PlatformSettingDto(
    decimal DefaultCommissionPercentage,
    decimal MinimumPayoutAmount,
    string InstaPayAddress,
    string InstaPayAccountName,
    DateTime UpdatedAt,
    string? UpdatedByAdminId);

public sealed record PlatformSettingUpdateDto(
    decimal DefaultCommissionPercentage,
    decimal MinimumPayoutAmount,
    string InstaPayAddress,
    string InstaPayAccountName);