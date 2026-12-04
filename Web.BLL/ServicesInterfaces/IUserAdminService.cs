using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface IUserAdminService
{
    Task<PagedResult<UserAdminDto>> GetUsersAsync(UserManagementFilter filter, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<string?> GetCredentialPathAsync(string userId, CancellationToken cancellationToken = default);
    Task<OperationResult> ApproveInstructorAsync(string userId, CancellationToken cancellationToken = default);
    Task<OperationResult> RejectInstructorAsync(string userId, string reason, CancellationToken cancellationToken = default);
    Task<OperationResult> ToggleDeactivateAsync(string userId, CancellationToken cancellationToken = default);
    Task<OperationResult> DeleteUserAsync(string userId, CancellationToken cancellationToken = default);
}
