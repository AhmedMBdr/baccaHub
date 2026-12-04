using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entites;

namespace Web.BLL.ServicesImplement;

public sealed class NotificationService : INotificationService
{
    private readonly EcommerceDbContext _context;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(EcommerceDbContext context, ILogger<NotificationService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task CreateAsync(
        string userId,
        string title,
        string message,
        string linkUrl,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId) ||
            string.IsNullOrWhiteSpace(title) ||
            string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        var notification = new Notification
        {
            UserId = userId,
            Title = Clamp(title.Trim(), 150),
            Message = Clamp(message.Trim(), 500),
            LinkUrl = Clamp(string.IsNullOrWhiteSpace(linkUrl) ? "/Notifications" : linkUrl.Trim(), 300),
            CreatedAt = DateTime.UtcNow
        };
        _context.Notifications.Add(notification);

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            _context.Entry(notification).State = EntityState.Detached;
            _logger.LogWarning(exception, "Notification could not be saved for user {UserId}.", userId);
        }
    }

    public async Task<IReadOnlyList<NotificationDto>> GetForUserAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<NotificationDto>();
        }

        return await _context.Notifications.AsNoTracking()
            .Where(notification => notification.UserId == userId)
            .OrderByDescending(notification => notification.CreatedAt)
            .ThenByDescending(notification => notification.NotificationId)
            .Take(50)
            .Select(notification => new NotificationDto(
                notification.NotificationId,
                notification.Title,
                notification.Message,
                notification.LinkUrl,
                notification.IsRead,
                notification.CreatedAt))
            .ToListAsync(cancellationToken);
    }

    public Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Task.FromResult(0);
        }

        return _context.Notifications.AsNoTracking()
            .CountAsync(notification => notification.UserId == userId && !notification.IsRead, cancellationToken);
    }

    public async Task<OperationResult> MarkReadAsync(
        string userId,
        int notificationId,
        CancellationToken cancellationToken = default)
    {
        var notification = await _context.Notifications
            .FirstOrDefaultAsync(item => item.NotificationId == notificationId && item.UserId == userId, cancellationToken);
        if (notification is null)
        {
            return new OperationResult(false, "الإشعار غير موجود.");
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await _context.SaveChangesAsync(cancellationToken);
        }

        return new OperationResult(true, null);
    }

    public async Task<OperationResult> MarkAllReadAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return new OperationResult(false, "تعذر تحديد المستخدم.");
        }

        await _context.Notifications
            .Where(notification => notification.UserId == userId && !notification.IsRead)
            .ExecuteUpdateAsync(
                update => update.SetProperty(notification => notification.IsRead, true),
                cancellationToken);
        return new OperationResult(true, null);
    }

    private static string Clamp(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];
}
