using Microsoft.AspNetCore.Mvc;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Enums;

namespace Web.Areas.Admin.Controllers;

public sealed class TicketsController : AdminControllerBase
{
    private readonly ISupportTicketService _supportTicketService;

    public TicketsController(ISupportTicketService supportTicketService)
    {
        _supportTicketService = supportTicketService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(TicketStatus? status, CancellationToken cancellationToken)
    {
        if (status is not null && !Enum.IsDefined(status.Value))
        {
            return BadRequest();
        }

        ViewBag.Status = status;
        return View(await _supportTicketService.GetAllAsync(status, cancellationToken));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Reply(
        int id,
        string? reply,
        bool resolve,
        TicketStatus? status,
        CancellationToken cancellationToken)
    {
        var result = await _supportTicketService.ReplyAsync(id, reply, resolve, cancellationToken);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "تم حفظ الرد على التذكرة." : result.Error ?? "تعذر تحديث التذكرة.";
        return RedirectToAction(nameof(Index), new { status });
    }
}
