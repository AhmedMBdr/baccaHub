using Web.DAL.Enums;

namespace Web.DAL.Entities;

public class PayoutRequest
{
    public int PayoutRequestId { get; set; }
    public string InstructorId { get; set; } = null!;
    public decimal Amount { get; set; }
    public string PayoutMethod { get; set; } = null!;
    public string AccountDetails { get; set; } = null!;
    public PayoutStatus Status { get; set; } = PayoutStatus.Pending;
    public string? AdminTransactionRef { get; set; }
    public string? AdminNotes { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}
