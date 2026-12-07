using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Web.BLL;
using Web.BLL.DTOs;
using Web.BLL.Options;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel.Payments;

namespace Web.Controllers;

[Route("Payments")]
[Authorize(Roles = AppRoles.Student)]
public sealed class PaymentsController : Controller
{
    private const long MaxReceiptBytes = 5 * 1024 * 1024;
    private const long MaxReceiptRequestBytes = MaxReceiptBytes + 128 * 1024;
    private static readonly byte[] PngSignature = [137, 80, 78, 71, 13, 10, 26, 10];
    private readonly IPaymentService _paymentService;
    private readonly IEnrollmentService _enrollmentService;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<PaymentsController> _logger;
    private readonly bool _allowSimulatedPayments;

    public PaymentsController(
        IPaymentService paymentService,
        IEnrollmentService enrollmentService,
        IWebHostEnvironment environment,
        ILogger<PaymentsController> logger,
        IOptions<PaymentOptions> paymentOptions)
    {
        _paymentService = paymentService;
        _enrollmentService = enrollmentService;
        _environment = environment;
        _logger = logger;
        _allowSimulatedPayments = paymentOptions.Value.AllowSimulatedPayments;
    }

    [HttpGet("Checkout/{courseId:int}")]
    public async Task<IActionResult> Checkout(int courseId, string? couponCode, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Challenge();
        var checkout = await _paymentService.GetCheckoutAsync(userId, courseId, couponCode, cancellationToken);
        return checkout is null ? NotFound() : View(checkout);
    }

    [HttpPost("Checkout/{courseId:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Checkout(
        int courseId,
        string paymentMethod,
        string? couponCode,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Challenge();
        var checkout = await _paymentService.GetCheckoutAsync(userId, courseId, couponCode, cancellationToken);
        if (checkout is null) return NotFound();
        if (checkout.CouponError is not null)
        {
            ModelState.AddModelError(nameof(couponCode), checkout.CouponError);
            return View(checkout);
        }

        return paymentMethod switch
        {
            PaymentMethods.BankCard => RedirectToAction(nameof(SimulateCard), new { courseId, couponCode }),
            PaymentMethods.VodafoneCash => RedirectToAction(nameof(SimulateWallet), new { courseId, couponCode }),
            PaymentMethods.InstaPay => RedirectToAction(nameof(InstaPay), new { courseId, couponCode }),
            _ => InvalidCheckout(checkout)
        };
    }

    [HttpGet("SimulateCard/{courseId:int}")]
    public async Task<IActionResult> SimulateCard(int courseId, string? couponCode, CancellationToken cancellationToken)
    {
        if (!_allowSimulatedPayments) return NotFound();
        var checkout = await GetCheckoutAsync(courseId, couponCode, cancellationToken);
        return checkout is null ? NotFound() : View(ToSimulationViewModel(checkout));
    }

    [HttpPost("SimulateCard/{courseId:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SimulateCard(
        int courseId,
        PaymentSimulationViewModel model,
        CancellationToken cancellationToken)
    {
        if (!_allowSimulatedPayments) return NotFound();
        return await CompleteSimulationAsync(courseId, model, PaymentMethods.BankCard, cancellationToken);
    }

    [HttpGet("SimulateWallet/{courseId:int}")]
    public async Task<IActionResult> SimulateWallet(int courseId, string? couponCode, CancellationToken cancellationToken)
    {
        if (!_allowSimulatedPayments) return NotFound();
        var checkout = await GetCheckoutAsync(courseId, couponCode, cancellationToken);
        return checkout is null ? NotFound() : View(ToSimulationViewModel(checkout));
    }

    [HttpPost("SimulateWallet/{courseId:int}"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SimulateWallet(
        int courseId,
        PaymentSimulationViewModel model,
        CancellationToken cancellationToken)
    {
        if (!_allowSimulatedPayments) return NotFound();
        return await CompleteSimulationAsync(courseId, model, PaymentMethods.VodafoneCash, cancellationToken);
    }

    [HttpGet("InstaPay/{courseId:int}")]
    public async Task<IActionResult> InstaPay(int courseId, string? couponCode, CancellationToken cancellationToken)
    {
        var checkout = await GetCheckoutAsync(courseId, couponCode, cancellationToken);
        return checkout is null ? NotFound() : View(ToInstaPayViewModel(checkout));
    }

    [HttpPost("InstaPay/{courseId:int}"), ValidateAntiForgeryToken, RequestSizeLimit(MaxReceiptRequestBytes)]
    public async Task<IActionResult> InstaPay(
        int courseId,
        InstaPayPaymentViewModel model,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Challenge();
        var checkout = await _paymentService.GetCheckoutAsync(userId, courseId, model.CouponCode, cancellationToken);
        if (checkout is null) return NotFound();
        if (checkout.CouponError is not null)
        {
            ModelState.AddModelError(nameof(model.CouponCode), checkout.CouponError);
        }

        if (!ModelState.IsValid)
        {
            return View(ToInstaPayViewModel(checkout, model.ReferenceNumber, model.Receipt));
        }

        var savedReceipt = await SaveReceiptAsync(model.Receipt!, cancellationToken);
        if (savedReceipt is null)
        {
            return View(ToInstaPayViewModel(checkout, model.ReferenceNumber, model.Receipt));
        }

        var result = await _paymentService.SubmitInstaPayPaymentAsync(
            userId,
            courseId,
            model.CouponCode,
            model.ReferenceNumber,
            savedReceipt.RelativePath,
            cancellationToken);
        if (!result.Succeeded)
        {
            DeleteReceipt(savedReceipt.FullPath);
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر إرسال إثبات الدفع.");
            return View(ToInstaPayViewModel(checkout, model.ReferenceNumber, model.Receipt));
        }

        return RedirectToAction(nameof(Pending));
    }

    [HttpGet("Completed/{courseId:int}")]
    public async Task<IActionResult> Completed(int courseId, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Challenge();
        if (!await _enrollmentService.IsEnrolledAsync(userId, courseId, cancellationToken)) return NotFound();
        return View(courseId);
    }

    [HttpGet("Pending")]
    public IActionResult Pending() => View();

    private async Task<IActionResult> CompleteSimulationAsync(
        int courseId,
        PaymentSimulationViewModel model,
        string paymentMethod,
        CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return Challenge();
        var checkout = await _paymentService.GetCheckoutAsync(userId, courseId, model.CouponCode, cancellationToken);
        if (checkout is null) return NotFound();
        if (checkout.CouponError is not null)
        {
            ModelState.AddModelError(nameof(model.CouponCode), checkout.CouponError);
        }
        if (paymentMethod == PaymentMethods.BankCard && string.IsNullOrWhiteSpace(model.CardNumber))
        {
            ModelState.AddModelError(nameof(model.CardNumber), "أدخل رقم البطاقة.");
        }
        if (paymentMethod == PaymentMethods.VodafoneCash && string.IsNullOrWhiteSpace(model.WalletNumber))
        {
            ModelState.AddModelError(nameof(model.WalletNumber), "أدخل رقم المحفظة.");
        }

        if (!ModelState.IsValid)
        {
            return View(paymentMethod == PaymentMethods.BankCard ? "SimulateCard" : "SimulateWallet",
                ToSimulationViewModel(checkout, model.CardNumber, model.WalletNumber, model.OtpCode));
        }

        var result = await _paymentService.CompleteSimulatedPaymentAsync(
            userId, courseId, paymentMethod, model.CouponCode, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Error == "Simulated payments are not allowed.")
            {
                return NotFound();
            }
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر إتمام الدفع.");
            return View(paymentMethod == PaymentMethods.BankCard ? "SimulateCard" : "SimulateWallet",
                ToSimulationViewModel(checkout, model.CardNumber, model.WalletNumber, model.OtpCode));
        }

        return RedirectToAction(nameof(Completed), new { courseId });
    }

    private async Task<CourseCheckoutDto?> GetCheckoutAsync(int courseId, string? couponCode, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (userId is null) return null;
        return await _paymentService.GetCheckoutAsync(userId, courseId, couponCode, cancellationToken);
    }

    private string? CurrentUserId()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return string.IsNullOrWhiteSpace(userId) ? null : userId;
    }

    private IActionResult InvalidCheckout(CourseCheckoutDto checkout)
    {
        ModelState.AddModelError("paymentMethod", "اختر طريقة دفع صحيحة.");
        return View(nameof(Checkout), checkout);
    }

    private async Task<SavedReceipt?> SaveReceiptAsync(IFormFile receipt, CancellationToken cancellationToken)
    {
        if (receipt.Length is <= 0 or > MaxReceiptBytes)
        {
            ModelState.AddModelError(nameof(InstaPayPaymentViewModel.Receipt), "حجم الإيصال يجب ألا يتجاوز 5 ميجابايت.");
            return null;
        }

        await using var input = receipt.OpenReadStream();
        var signature = new byte[8];
        var bytesRead = 0;
        while (bytesRead < signature.Length)
        {
            var read = await input.ReadAsync(signature.AsMemory(bytesRead), cancellationToken);
            if (read == 0) break;
            bytesRead += read;
        }

        var isPng = bytesRead == PngSignature.Length && signature.SequenceEqual(PngSignature);
        var isJpeg = bytesRead >= 3 && signature[0] == 0xFF && signature[1] == 0xD8 && signature[2] == 0xFF;
        if ((!isPng && !isJpeg) || !input.CanSeek)
        {
            ModelState.AddModelError(nameof(InstaPayPaymentViewModel.Receipt), "ارفع إيصالًا بصيغة PNG أو JPEG.");
            return null;
        }

        input.Position = 0;
        var extension = isPng ? ".png" : ".jpg";
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var directory = Path.Combine(_environment.ContentRootPath, "App_Data", "PaymentProofs");
        var fullPath = Path.Combine(directory, fileName);
        try
        {
            Directory.CreateDirectory(directory);
            await using var output = new FileStream(
                fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous);
            await input.CopyToAsync(output, cancellationToken);
            return new SavedReceipt($"App_Data/PaymentProofs/{fileName}", fullPath);
        }
        catch (IOException exception)
        {
            _logger.LogError(exception, "Could not store InstaPay receipt.");
            ModelState.AddModelError(nameof(InstaPayPaymentViewModel.Receipt), "تعذر حفظ الإيصال الآن.");
            return null;
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.LogError(exception, "Permission denied while storing InstaPay receipt.");
            ModelState.AddModelError(nameof(InstaPayPaymentViewModel.Receipt), "تعذر حفظ الإيصال الآن.");
            return null;
        }
    }

    private void DeleteReceipt(string path)
    {
        try
        {
            System.IO.File.Delete(path);
        }
        catch (IOException exception)
        {
            _logger.LogError(exception, "Could not remove an unreferenced payment receipt.");
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.LogError(exception, "Permission denied while removing an unreferenced payment receipt.");
        }
    }

    private static PaymentSimulationViewModel ToSimulationViewModel(
        CourseCheckoutDto checkout,
        string cardNumber = "",
        string walletNumber = "",
        string otpCode = "")
    {
        return new PaymentSimulationViewModel
        {
            CourseId = checkout.CourseId,
            CourseTitle = checkout.CourseTitle,
            AmountDue = checkout.AmountDue,
            CouponCode = checkout.CouponCode,
            CouponError = checkout.CouponError,
            CardNumber = cardNumber,
            WalletNumber = walletNumber,
            OtpCode = otpCode
        };
    }

    private static InstaPayPaymentViewModel ToInstaPayViewModel(
        CourseCheckoutDto checkout,
        string referenceNumber = "",
        IFormFile? receipt = null)
    {
        return new InstaPayPaymentViewModel
        {
            CourseId = checkout.CourseId,
            CourseTitle = checkout.CourseTitle,
            AmountDue = checkout.AmountDue,
            InstaPayAddress = checkout.InstaPayAddress,
            InstaPayAccountName = checkout.InstaPayAccountName,
            CouponCode = checkout.CouponCode,
            ReferenceNumber = referenceNumber,
            Receipt = receipt
        };
    }

    private sealed record SavedReceipt(string RelativePath, string FullPath);
}
