using Web.DAL.Enums;

namespace Web.BLL.DTOs;

public sealed record SupportTicketDto(
    int SupportTicketId,
    string? UserId,
    string UserName,
    string Subject,
    string Category,
    string Message,
    TicketStatus Status,
    string AdminReply,
    DateTime CreatedAt,
    DateTime? ResolvedAt,
    string? GuestEmail);
