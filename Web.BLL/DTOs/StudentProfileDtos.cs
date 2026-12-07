namespace Web.BLL.DTOs;

public sealed record StudentProfileDto(
    string FullName,
    string? Bio,
    string? Email,
    DateTime CreatedAt);