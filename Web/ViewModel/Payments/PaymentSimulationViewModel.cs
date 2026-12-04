using System.ComponentModel.DataAnnotations;

namespace Web.ViewModel.Payments;

public sealed class PaymentSimulationViewModel
{
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public decimal AmountDue { get; set; }
    public string? CouponCode { get; set; }
    public string? CouponError { get; set; }

    [RegularExpression(@"^\d{13,19}$", ErrorMessage = "أدخل رقم بطاقة من 13 إلى 19 رقمًا.")]
    public string CardNumber { get; set; } = string.Empty;

    [RegularExpression(@"^01[0125]\d{8}$", ErrorMessage = "أدخل رقم محفظة Vodafone Cash صحيحًا.")]
    public string WalletNumber { get; set; } = string.Empty;

    [Required, RegularExpression(@"^\d{6}$", ErrorMessage = "رمز التحقق يجب أن يتكون من 6 أرقام.")]
    public string OtpCode { get; set; } = string.Empty;
}

public sealed class InstaPayPaymentViewModel
{
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public decimal AmountDue { get; set; }
    public string InstaPayAddress { get; set; } = string.Empty;
    public string InstaPayAccountName { get; set; } = string.Empty;
    public string? CouponCode { get; set; }

    [Required, StringLength(100)]
    public string ReferenceNumber { get; set; } = string.Empty;

    [Required]
    public IFormFile? Receipt { get; set; }
}
