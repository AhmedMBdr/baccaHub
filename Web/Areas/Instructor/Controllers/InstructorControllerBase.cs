using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.BLL;

namespace Web.Areas.Instructor.Controllers;

/// <summary>
/// Base for every Instructor-area controller. Only users with the Instructor role
/// (granted by an admin, see UserAdminService.ApproveInstructorAsync) can enter.
/// ActorContext carries the instructor's id so services can enforce ownership.
/// </summary>
[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public abstract class InstructorControllerBase : Controller
{
    protected ActorContext ActorContext => new(false, User.FindFirstValue(ClaimTypes.NameIdentifier));
}
