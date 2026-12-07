namespace Web.DAL.Entities;

public class PlatformSetting
{
    public int Id { get; set; }
    public decimal DefaultCommissionPercentage { get; set; } = 15.00m;
    public decimal MinimumPayoutAmount { get; set; } = 200.00m;
    public string InstaPayAddress { get; set; } = null!;
    public string InstaPayAccountName { get; set; } = null!;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedByAdminId { get; set; }
}
