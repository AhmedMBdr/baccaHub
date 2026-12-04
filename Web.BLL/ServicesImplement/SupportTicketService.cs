using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entites;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement;

public sealed class SupportTicketService : ISupportTicketService
{
    private readonly EcommerceDbContext _context;
    private readonly INotificationService? _notificationService;

    public SupportTicketService(
        EcommerceDbContext context,
        INotificationService? notificationService = null)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public async Task<OperationResult> CreateAsync(
        string? userId,
        string subject,
        string category,
        string message,
        CancellationToken cancellationToken = default,
        string? guestName = null,
        string? guestEmail = null)
    {
        subject = subject?.Trim() ?? string.Empty;
        category = category?.Trim() ?? string.Empty;
        message = message?.Trim() ?? string.Empty;
        userId = string.IsNullOrWhiteSpace(userId) ? null : userId;

        if (userId is null)
        {
            guestName = guestName?.Trim();
            guestEmail = guestEmail?.Trim();
            if (guestName is null or { Length: 0 or > 150 })
            {
                return new OperationResult(false, "اكتب اسمك حتى نتمكن من الرد عليك.");
            }

            if (guestEmail is null || guestEmail.Length > 254 || !MailAddress.TryCreate(guestEmail, out _))
            {
                return new OperationResult(false, "اكتب بريدًا إلكترونيًا صالحًا حتى نتمكن من الرد عليك.");
            }
        }

        if (subject.Length is 0 or > 200)
        {
            return new OperationResult(false, "اكتب موضوعًا لا يتجاوز 200 حرف.");
        }

        if (category.Length is 0 or > 50)
        {
            return new OperationResult(false, "اختر تصنيفًا صالحًا للرسالة.");
        }

        if (message.Length is 0 or > 3000)
        {
            return new OperationResult(false, "اكتب رسالة لا تتجاوز 3000 حرف.");
        }

        _context.SupportTickets.Add(new SupportTicket
        {
            UserId = userId,
            GuestName = userId is null ? guestName : null,
            GuestEmail = userId is null ? guestEmail : null,
            Subject = subject,
            Category = category,
            Message = message,
            Status = TicketStatus.Open,
            AdminReply = string.Empty,
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync(cancellationToken);
        return new OperationResult(true, null);
    }

    public async Task<IReadOnlyList<SupportTicketDto>> GetForUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<SupportTicketDto>();
        }

        var tickets = _context.SupportTickets.AsNoTracking()
            .Where(ticket => ticket.UserId == userId)
            .OrderByDescending(ticket => ticket.CreatedAt)
            .ThenByDescending(ticket => ticket.SupportTicketId);
        return await Project(tickets).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<SupportTicketDto>> GetAllAsync(
        TicketStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var tickets = _context.SupportTickets.AsNoTracking();
        if (status is not null)
        {
            tickets = tickets.Where(ticket => ticket.Status == status);
        }

        var ordered = tickets
            .OrderBy(ticket => ticket.Status)
            .ThenByDescending(ticket => ticket.CreatedAt)
            .Take(200);
        return await Project(ordered).ToListAsync(cancellationToken);
    }

    public async Task<OperationResult> ReplyAsync(
        int ticketId,
        string? reply,
        bool resolve,
        CancellationToken cancellationToken = default)
    {
        reply = reply?.Trim();
        if (reply?.Length > 3000)
        {
            return new OperationResult(false, "الرد يجب ألا يتجاوز 3000 حرف.");
        }

        if (string.IsNullOrWhiteSpace(reply) && !resolve)
        {
            return new OperationResult(false, "اكتب ردًا أو اختر إغلاق التذكرة.");
        }

        var ticket = await _context.SupportTickets
            .FirstOrDefaultAsync(item => item.SupportTicketId == ticketId, cancellationToken);
        if (ticket is null)
        {
            return new OperationResult(false, "التذكرة غير موجودة.");
        }

        if (ticket.Status == TicketStatus.Closed)
        {
            return new OperationResult(false, "التذكرة مغلقة بالفعل.");
        }

        if (!string.IsNullOrWhiteSpace(reply))
        {
            ticket.AdminReply = reply;
        }

        ticket.Status = resolve ? TicketStatus.Resolved : TicketStatus.InProgress;
        ticket.ResolvedAt = resolve ? DateTime.UtcNow : null;
        await _context.SaveChangesAsync(cancellationToken);

        if (_notificationService is not null && ticket.UserId is not null)
        {
            await _notificationService.CreateAsync(
                ticket.UserId,
                resolve ? "تم إغلاق تذكرة الدعم" : "تم الرد على تذكرة الدعم",
                $"تذكرة «{ticket.Subject}»: {ticket.AdminReply}",
                "/Contact",
                cancellationToken);
        }

        return new OperationResult(true, null);
    }

    private IQueryable<SupportTicketDto> Project(IQueryable<SupportTicket> tickets)
    {
        return from ticket in tickets
               join user in _context.Users.AsNoTracking() on ticket.UserId equals user.Id into users
               from user in users.DefaultIfEmpty()
               select new SupportTicketDto(
                   ticket.SupportTicketId,
                   ticket.UserId,
                   user != null ? user.FullName : ticket.GuestName ?? "زائر",
                   ticket.Subject,
                   ticket.Category,
                   ticket.Message,
                   ticket.Status,
                   ticket.AdminReply,
                   ticket.CreatedAt,
                   ticket.ResolvedAt,
                   ticket.GuestEmail);
    }
}
