using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.BLL;

namespace Web.Areas.Admin.Controllers
{
    /// <summary>
    /// Base for every Admin-area controller. The two attributes are the whole access rule:
    /// the Area decides routing, [Authorize(Roles="Admin")] blocks everyone else.
    /// ActorContext(IsAdmin: true) tells services to skip instructor-ownership filters.
    /// </summary>
    [Area("Admin")]
    [Authorize(Roles = AppRoles.Admin)]
    public abstract class AdminControllerBase : Controller
    {
        protected ActorContext ActorContext => new(true, null);
    }
}