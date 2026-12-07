using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.BLL;

namespace Web.Areas.Instructor.Controllers;

[Area("Instructor")]
[Authorize(Roles = AppRoles.Instructor)]
public abstract class InstructorControllerBase : Controller
{
    protected ActorContext ActorContext => new(false, User.FindFirstValue(ClaimTypes.NameIdentifier));
}
