namespace Web.ViewModel.Admin;

public sealed class AdminUsersIndexViewModel
{
    public required IReadOnlyList<AdminUserRowViewModel> Users { get; init; }
    public required Web.BLL.DTOs.UserManagementFilter Filter { get; init; }
    public required int Page { get; init; }
    public required int TotalPages { get; init; }
    public required int TotalCount { get; init; }
}

public sealed record AdminUserRowViewModel(
    string UserId,
    string FullName,
    string Email,
    string StatusLabel,
    bool IsActive,
    string? CredentialOriginalFileName,
    bool CanReviewInstructor);
