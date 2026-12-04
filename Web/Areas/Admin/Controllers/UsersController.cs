using Microsoft.AspNetCore.Mvc;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.Infrastructure;
using Web.ViewModel.Admin;

namespace Web.Areas.Admin.Controllers;

public sealed class UsersController : AdminControllerBase
{
    private readonly IUserAdminService _userAdminService;
    private readonly IInstructorDocumentStorage _documentStorage;

    public UsersController(IUserAdminService userAdminService, IInstructorDocumentStorage documentStorage)
    {
        _userAdminService = userAdminService;
        _documentStorage = documentStorage;
    }

    [HttpGet]
    public async Task<IActionResult> Index(UserManagementFilter filter = UserManagementFilter.All, int page = 1, int pageSize = 25, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(filter))
        {
            return BadRequest();
        }

        var result = await _userAdminService.GetUsersAsync(filter, page, pageSize, cancellationToken);
        return View(new AdminUsersIndexViewModel
        {
            Users = result.Items.Select(user => new AdminUserRowViewModel(
                user.UserId,
                user.FullName,
                user.Email,
                GetStatusLabel(user.AccountStatus),
                user.IsActive,
                user.CredentialOriginalFileName,
                user.AccountStatus == Web.DAL.Enums.AccountStatus.PendingApproval)).ToList(),
            Filter = filter,
            Page = result.Page,
            TotalPages = result.TotalPages,
            TotalCount = result.TotalCount
        });
    }

    [HttpGet]
    public async Task<IActionResult> GetCredential(string userId, CancellationToken cancellationToken)
    {
        var relativePath = await _userAdminService.GetCredentialPathAsync(userId, cancellationToken);
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return NotFound();
        }

        var fullPath = _documentStorage.GetFullPath(relativePath);
        return System.IO.File.Exists(fullPath)
            ? PhysicalFile(fullPath, "application/octet-stream", Path.GetFileName(fullPath))
            : NotFound();
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ApproveInstructor(string userId, UserManagementFilter filter = UserManagementFilter.PendingInstructors, CancellationToken cancellationToken = default)
    {
        var result = await _userAdminService.ApproveInstructorAsync(userId, cancellationToken);
        SetMessage(result, "تمت الموافقة على طلب المدرب.");
        return RedirectToAction(nameof(Index), new { filter });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectInstructor(string userId, string reason, UserManagementFilter filter = UserManagementFilter.PendingInstructors, CancellationToken cancellationToken = default)
    {
        var result = await _userAdminService.RejectInstructorAsync(userId, reason, cancellationToken);
        SetMessage(result, "تم رفض طلب المدرب.");
        return RedirectToAction(nameof(Index), new { filter });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleDeactivate(string userId, UserManagementFilter filter = UserManagementFilter.All, CancellationToken cancellationToken = default)
    {
        var result = await _userAdminService.ToggleDeactivateAsync(userId, cancellationToken);
        SetMessage(result, result.Succeeded ? "تم تحديث حالة الحساب." : string.Empty);
        return RedirectToAction(nameof(Index), new { filter });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(string userId, UserManagementFilter filter = UserManagementFilter.All, CancellationToken cancellationToken = default)
    {
        var result = await _userAdminService.DeleteUserAsync(userId, cancellationToken);
        SetMessage(result, "تم حذف المستخدم.");
        return RedirectToAction(nameof(Index), new { filter });
    }

    private void SetMessage(OperationResult result, string successMessage)
    {
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? successMessage : result.Error ?? "تعذر تنفيذ العملية.";
    }

    private static string GetStatusLabel(Web.DAL.Enums.AccountStatus status)
    {
        return status switch
        {
            Web.DAL.Enums.AccountStatus.Active => "نشط",
            Web.DAL.Enums.AccountStatus.PendingApproval => "قيد المراجعة",
            Web.DAL.Enums.AccountStatus.Rejected => "مرفوض",
            Web.DAL.Enums.AccountStatus.Deactivated => "معطّل",
            _ => "غير معروف"
        };
    }
}
