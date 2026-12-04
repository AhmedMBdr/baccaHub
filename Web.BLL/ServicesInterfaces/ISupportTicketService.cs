using Web.BLL.DTOs;
using Web.DAL.Enums;

namespace Web.BLL.ServicesInterfaces;

public interface ISupportTicketService
{
    Task<OperationResult> CreateAsync(
        string? userId,
        string subject,
        string category,
        string message,
        CancellationToken cancellationToken = default,
        string? guestName = null,
        string? guestEmail = null);

    Task<IReadOnlyList<SupportTicketDto>> GetForUserAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SupportTicketDto>> GetAllAsync(
        TicketStatus? status = null,
        CancellationToken cancellationToken = default);

    Task<OperationResult> ReplyAsync(
        int ticketId,
        string? reply,
        bool resolve,
        CancellationToken cancellationToken = default);
}
