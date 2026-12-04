namespace Web.BLL.DTOs;

public sealed class CouponCreateDto
{
    public string Code { get; set; } = string.Empty;
    public decimal DiscountPercentage { get; set; }
    public int? CourseId { get; set; }
    public int MaxUses { get; set; }
    public DateTime ExpiresAt { get; set; }
}

public sealed record CouponDto(
    int CouponId,
    string Code,
    decimal DiscountPercentage,
    int? CourseId,
    string? CourseTitle,
    int MaxUses,
    int UsedCount,
    DateTime ExpiresAt,
    bool IsActive);
