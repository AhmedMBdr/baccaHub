using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.BLL;

namespace Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = AppRoles.Admin)]
    public abstract class AdminControllerBase : Controller
    {
        protected ActorContext ActorContext => new(true, null);
    }
}