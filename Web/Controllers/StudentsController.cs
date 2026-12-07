using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.BLL;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;

namespace Web.Controllers;

[Authorize]
public sealed class StudentsController : Controller
{
    private readonly IStudentProfileService _studentProfileService;
    private readonly IEnrollmentService _enrollmentService;

    public StudentsController(IStudentProfileService studentProfileService, IEnrollmentService enrollmentService)
    {
        _studentProfileService = studentProfileService;
        _enrollmentService = enrollmentService;
    }

    [HttpGet]
    public async Task<IActionResult> Profile(string id, CancellationToken cancellationToken)
    {
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var isInstructor = User.IsInRole(AppRoles.Instructor);

        if (!isAdmin && !isInstructor)
            return Forbid();

        bool includeEmail = isAdmin;

        if (isInstructor)
        {
            var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(instructorId))
                return Forbid();

            var hasActiveEnrollment = await _enrollmentService.HasActiveEnrollmentWithInstructorAsync(id, instructorId, cancellationToken);

            if (!hasActiveEnrollment)
                return Forbid();

            includeEmail = false;
        }

        var dto = await _studentProfileService.GetStudentProfileAsync(
            id,
            includeEmail,
            cancellationToken);

        if (dto is null)
            return NotFound();

        return View("Profile", dto);
    }
}
