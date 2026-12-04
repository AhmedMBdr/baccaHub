using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface INotificationService
{
    Task CreateAsync(
        string userId,
        string title,
        string message,
        string linkUrl,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<NotificationDto>> GetForUserAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(string userId, CancellationToken cancellationToken = default);

    Task<OperationResult> MarkReadAsync(string userId, int notificationId, CancellationToken cancellationToken = default);

    Task<OperationResult> MarkAllReadAsync(string userId, CancellationToken cancellationToken = default);
}
