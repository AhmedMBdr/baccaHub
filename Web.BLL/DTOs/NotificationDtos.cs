namespace Web.BLL.DTOs;

public sealed record NotificationDto(
    int NotificationId,
    string Title,
    string Message,
    string LinkUrl,
    bool IsRead,
    DateTime CreatedAt);
