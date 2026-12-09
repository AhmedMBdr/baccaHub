using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement;

public sealed class UserAdminService : IUserAdminService
{
    private readonly UserManager<User> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly AppDbContext _context;
    private readonly ILogger<UserAdminService> _logger;
    private readonly INotificationService? _notificationService;

    public UserAdminService(
        UserManager<User> userManager,
        RoleManager<IdentityRole> roleManager,
        AppDbContext context,
        ILogger<UserAdminService> logger,
        INotificationService? notificationService = null)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _context = context;
        _logger = logger;
        _notificationService = notificationService;
    }

    public async Task<PagedResult<UserAdminDto>> GetUsersAsync(
        UserManagementFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        (page, pageSize) = Paging.Normalize(page, pageSize);
        var users = _userManager.Users.AsNoTracking();
        switch (filter)
        {
            case UserManagementFilter.All:
                break;
            case UserManagementFilter.PendingInstructors:
                users = users.Where(user =>
                    user.AccountStatus == AccountStatus.PendingApproval &&
                    user.CredentialFilePath != null);
                break;
            case UserManagementFilter.Students:
            case UserManagementFilter.Instructors:
                var targetRoleName = filter == UserManagementFilter.Instructors ? AppRoles.Instructor : AppRoles.Student;
                var targetRoleId = await _roleManager.Roles
                    .Where(role => role.Name == targetRoleName)
                    .Select(role => role.Id)
                    .SingleOrDefaultAsync(cancellationToken);
                if (targetRoleId is null)
                {
                    return new PagedResult<UserAdminDto>([], 1, pageSize, 0);
                }

                users = users.Where(user => _context.UserRoles.Any(role =>
                    role.UserId == user.Id && role.RoleId == targetRoleId));
                break;
            case UserManagementFilter.Deactivated:
                users = users.Where(user =>
                    !user.IsActive || user.AccountStatus == AccountStatus.Deactivated);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(filter), filter, "Unknown user management filter.");
        }

        var totalCount = await users.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
        page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
        var items = await users
            .OrderByDescending(user => user.CreatedAt)
            .ThenBy(user => user.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new UserAdminDto(
                user.Id,
                user.FullName,
                user.Email ?? string.Empty,
                user.AccountStatus,
                user.IsActive,
                user.CredentialOriginalFileName))
            .ToListAsync(cancellationToken);

        return new PagedResult<UserAdminDto>(items, page, pageSize, totalCount);
    }

    public async Task<string?> GetCredentialPathAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.Users
            .AsNoTracking()
            .Where(item => item.Id == userId)
            .Select(item => new { item.CredentialFilePath })
            .FirstOrDefaultAsync(cancellationToken);
        return user?.CredentialFilePath;
    }

    public async Task<OperationResult> ApproveInstructorAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new OperationResult(false, "المستخدم غير موجود.");
        }

        if (user.AccountStatus != AccountStatus.PendingApproval || string.IsNullOrWhiteSpace(user.CredentialFilePath))
        {
            return new OperationResult(false, "لا يوجد طلب مدرب صالح للموافقة.");
        }

        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.Instructor);
        if (!roleResult.Succeeded)
        {
            LogIdentityErrors("assigning the Instructor role during approval", roleResult);
            return new OperationResult(false, "تعذر تفعيل دور المدرب.");
        }

        user.AccountStatus = AccountStatus.Active;
        user.IsActive = true;
        user.RejectionReason = null;
        user.LockoutEnd = null;
        var updateResult = await _userManager.UpdateAsync(user);
        if (updateResult.Succeeded)
        {
            if (_notificationService is not null)
            {
                await _notificationService.CreateAsync(
                    user.Id,
                    "تمت الموافقة على حساب المدرب",
                    "تمت الموافقة على طلبك. يمكنك الآن إنشاء كورساتك وإدارة محتواك.",
                    "/Instructor/Courses",
                    cancellationToken);
            }

            return new OperationResult(true, null);
        }

        LogIdentityErrors("activating an approved instructor", updateResult);
        var rollbackResult = await _userManager.RemoveFromRoleAsync(user, AppRoles.Instructor);
        if (!rollbackResult.Succeeded)
        {
            LogIdentityErrors("rolling back an instructor approval", rollbackResult);
        }

        return new OperationResult(false, "تعذر تفعيل حساب المدرب.");
    }

    public async Task<OperationResult> RejectInstructorAsync(string userId, string reason, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000)
        {
            return new OperationResult(false, "اكتب سببًا للرفض لا يتجاوز 1000 حرف.");
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new OperationResult(false, "المستخدم غير موجود.");
        }

        if (user.AccountStatus != AccountStatus.PendingApproval)
        {
            return new OperationResult(false, "هذا الحساب ليس طلب مدرب قيد المراجعة.");
        }

        user.AccountStatus = AccountStatus.Rejected;
        user.RejectionReason = reason.Trim();
        var result = await _userManager.UpdateAsync(user);
        if (result.Succeeded)
        {
            if (_notificationService is not null)
            {
                await _notificationService.CreateAsync(
                    user.Id,
                    "تم رفض طلب حساب المدرب",
                    $"تم رفض طلبك. السبب: {user.RejectionReason}",
                    "/Account/PendingApproval",
                    cancellationToken);
            }

            return new OperationResult(true, null);
        }

        LogIdentityErrors("rejecting an instructor application", result);
        return new OperationResult(false, "تعذر رفض طلب المدرب.");
    }

    public async Task<OperationResult> ToggleDeactivateAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new OperationResult(false, "المستخدم غير موجود.");
        }

        if (user.AccountStatus is AccountStatus.PendingApproval or AccountStatus.Rejected)
        {
            return new OperationResult(false, "لا يمكن تغيير حالة حساب قيد المراجعة أو مرفوض.");
        }

        var deactivate = user.AccountStatus != AccountStatus.Deactivated && user.IsActive;
        user.AccountStatus = deactivate ? AccountStatus.Deactivated : AccountStatus.Active;
        user.IsActive = !deactivate;
        user.LockoutEnd = deactivate ? DateTimeOffset.MaxValue : null;
        var result = await _userManager.UpdateAsync(user);
        if (result.Succeeded)
        {
            return new OperationResult(true, null);
        }

        LogIdentityErrors("changing a user's active state", result);
        return new OperationResult(false, "تعذر تحديث حالة الحساب.");
    }

    public async Task<OperationResult> DeleteUserAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return new OperationResult(false, "المستخدم غير موجود.");
        }

        var hasRelatedRecords =
            await _context.Courses.AnyAsync(course => course.InstructorId == userId, cancellationToken) ||
            await _context.Enrollments.AnyAsync(enrollment => enrollment.UserId == userId, cancellationToken) ||
            await _context.Payments.AnyAsync(payment => payment.UserId == userId, cancellationToken) ||
            await _context.Reviews.AnyAsync(review => review.UserId == userId, cancellationToken);
        if (hasRelatedRecords)
        {
            return new OperationResult(false, "لا يمكن حذف المستخدم لارتباط حسابه بكورسات أو اشتراكات أو مدفوعات أو تقييمات. عطّل الحساب بدلًا من ذلك.");
        }

        try
        {
            var result = await _userManager.DeleteAsync(user);
            if (result.Succeeded)
            {
                return new OperationResult(true, null);
            }

            LogIdentityErrors("deleting an unrelated user", result);
            return new OperationResult(false, "تعذر حذف المستخدم.");
        }
        catch (DbUpdateException exception)
        {
            _logger.LogWarning(exception, "Deleting user {UserId} was blocked by related database records.", userId);
            return new OperationResult(false, "لا يمكن حذف المستخدم لارتباط حسابه بسجلات أخرى. عطّل الحساب بدلًا من ذلك.");
        }
    }

    private void LogIdentityErrors(string operation, IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            _logger.LogError("Identity error while {Operation}: {Code} - {Description}", operation, error.Code, error.Description);
        }
    }
}
