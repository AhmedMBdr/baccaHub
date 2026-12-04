using Microsoft.AspNetCore.Mvc;
using Web.BLL.ServicesInterfaces;

namespace Web.Areas.Admin.Controllers;

public sealed class PayoutsController : AdminControllerBase
{
    private readonly IPayoutService _payoutService;

    public PayoutsController(IPayoutService payoutService)
    {
        _payoutService = payoutService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await _payoutService.GetPendingAsync(cancellationToken));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Transfer(int id, string reference, string? notes, CancellationToken cancellationToken)
    {
        var result = await _payoutService.MarkTransferredAsync(id, reference, notes, cancellationToken);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "تم تسجيل التحويل." : result.Error ?? "تعذر تسجيل التحويل.";
        return RedirectToAction(nameof(Index));
    }
}
