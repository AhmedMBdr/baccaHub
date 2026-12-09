using Web.DAL.Enums;

namespace Web.BLL.DTOs;

public enum UserManagementFilter
{
    All = 0,
    PendingInstructors = 1,
    Students = 2,
    Deactivated = 3,
    Instructors = 4
}

public sealed record UserAdminDto(
    string UserId,
    string FullName,
    string Email,
    AccountStatus AccountStatus,
    bool IsActive,
    string? CredentialOriginalFileName);
