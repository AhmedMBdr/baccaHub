namespace Web.DAL.Entities;

public class Coupon
{
    public int CouponId { get; set; }
    public string Code { get; set; } = null!;
    public decimal DiscountPercentage { get; set; }
    public int? CourseId { get; set; }
    public Course? Course { get; set; }
    public string CreatedByUserId { get; set; } = null!;
    public int MaxUses { get; set; }
    public int UsedCount { get; set; }
    public DateTime ExpiresAt { get; set; }
    public bool IsActive { get; set; }
}
