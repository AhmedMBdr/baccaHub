using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Web.BLL.ServicesInterfaces;

namespace Web.Areas.Admin.Controllers;

public sealed class PaymentsController : AdminControllerBase
{
    private readonly IPaymentService _paymentService;
    private readonly IWebHostEnvironment _environment;

    public PaymentsController(IPaymentService paymentService, IWebHostEnvironment environment)
    {
        _paymentService = paymentService;
        _environment = environment;
    }

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        return View(await _paymentService.GetPendingInstaPayAsync(cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> GetReceiptImage(int id, CancellationToken cancellationToken)
    {
        var storedPath = await _paymentService.GetInstaPayReceiptPathAsync(id, cancellationToken);
        if (string.IsNullOrWhiteSpace(storedPath)) return NotFound();

        var fileName = Path.GetFileName(storedPath);
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        var contentType = extension switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => null
        };
        if (contentType is null) return NotFound();

        var directory = Path.GetFullPath(Path.Combine(_environment.ContentRootPath, "App_Data", "PaymentProofs"));
        var fullPath = Path.GetFullPath(Path.Combine(directory, fileName));
        if (!fullPath.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
            !System.IO.File.Exists(fullPath))
        {
            return NotFound();
        }

        return PhysicalFile(fullPath, contentType);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(int id, bool approve, string? notes, CancellationToken cancellationToken)
    {
        var adminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(adminId)) return Challenge();
        var result = await _paymentService.ReviewInstaPayAsync(adminId, id, approve, notes, cancellationToken);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded
                ? (approve ? "تم اعتماد الدفع وتفعيل الاشتراك." : "تم رفض الدفع.")
                : result.Error ?? "تعذر مراجعة الدفع.";
        return RedirectToAction(nameof(Index));
    }
}
