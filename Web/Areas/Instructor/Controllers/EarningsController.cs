using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel.Instructor;

namespace Web.Areas.Instructor.Controllers;

public sealed class EarningsController : InstructorControllerBase
{
    private static readonly IReadOnlyList<SelectListItem> PayoutMethods =
    [
        new("InstaPay", "InstaPay"),
        new("Vodafone Cash", "Vodafone Cash"),
        new("Bank Transfer", "Bank Transfer")
    ];

    private readonly IPayoutService _payoutService;

    public EarningsController(IPayoutService payoutService)
    {
        _payoutService = payoutService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        return await BuildViewAsync(instructorId, new PayoutRequestFormViewModel(), cancellationToken);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestPayout(
        [Bind(Prefix = nameof(EarningsViewModel.Request))] PayoutRequestFormViewModel model,
        CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        if (!ModelState.IsValid)
        {
            return await BuildViewAsync(instructorId, model, cancellationToken);
        }

        var result = await _payoutService.RequestAsync(
            instructorId, model.Amount, model.PayoutMethod, model.AccountDetails, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر إرسال طلب السحب.");
            return await BuildViewAsync(instructorId, model, cancellationToken);
        }

        TempData["SuccessMessage"] = "تم إرسال طلب السحب للمراجعة.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> BuildViewAsync(
        string instructorId,
        PayoutRequestFormViewModel request,
        CancellationToken cancellationToken)
    {
        var earnings = await _payoutService.GetEarningsAsync(instructorId, cancellationToken);
        if (earnings is null) return Problem("تعذر تحميل بيانات الأرباح.");

        return View("Index", new EarningsViewModel
        {
            Earnings = earnings,
            Requests = await _payoutService.GetForInstructorAsync(instructorId, cancellationToken),
            Request = request,
            PayoutMethods = PayoutMethods
        });
    }
}
