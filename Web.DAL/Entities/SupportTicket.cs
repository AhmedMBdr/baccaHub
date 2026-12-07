using Web.DAL.Enums;

namespace Web.DAL.Entities;

public class SupportTicket
{
    public int SupportTicketId { get; set; }
    public string? UserId { get; set; }
    public string? GuestName { get; set; }
    public string? GuestEmail { get; set; }
    public string Subject { get; set; } = null!;
    public string Category { get; set; } = null!;
    public string Message { get; set; } = null!;
    public TicketStatus Status { get; set; } = TicketStatus.Open;
    public string AdminReply { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}
