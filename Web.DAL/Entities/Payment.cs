namespace Web.DAL.Entities;

public class Payment
{
    public int PaymentId { get; set; }
    public string UserId { get; set; } = null!;
    public int CourseId { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = null!;
    public string Status { get; set; } = null!;
    public string? TransactionId { get; set; }
    public DateTime PaymentDate { get; set; }
    public decimal OriginalCoursePrice { get; set; }
    public decimal DiscountAmount { get; set; } = 0m;
    public int? CouponId { get; set; }
    public Coupon? Coupon { get; set; }
    public decimal PlatformFeePercentage { get; set; }
    public decimal PlatformFeeAmount { get; set; }
    public decimal InstructorNetAmount { get; set; }
    public string? ReferenceNumber { get; set; }
    public string? ProofImagePath { get; set; }
    public string? AdminNotes { get; set; }
    public DateTime? VerifiedAt { get; set; }
}
