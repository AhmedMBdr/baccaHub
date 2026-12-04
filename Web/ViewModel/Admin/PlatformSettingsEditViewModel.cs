using System.ComponentModel.DataAnnotations;

namespace Web.ViewModel.Admin;

public sealed class PlatformSettingsEditViewModel
{
    [Range(typeof(decimal), "0", "100")]
    public decimal DefaultCommissionPercentage { get; set; }

    [Range(typeof(decimal), "0", "99999999")]
    public decimal MinimumPayoutAmount { get; set; }

    [Required, StringLength(150)]
    public string InstaPayAddress { get; set; } = string.Empty;

    [Required, StringLength(150)]
    public string InstaPayAccountName { get; set; } = string.Empty;
}
