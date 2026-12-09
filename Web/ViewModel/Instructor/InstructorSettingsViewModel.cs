using System.ComponentModel.DataAnnotations;

namespace Web.ViewModel.Instructor;

public sealed class InstructorSettingsViewModel : IValidatableObject
{
    [StringLength(150, ErrorMessage = "يجب ألا يتجاوز العنوان التعريفي 150 حرفًا.")]
    public string? Headline { get; set; }

    [StringLength(1500, ErrorMessage = "يجب ألا تتجاوز النبذة التعريفية 1500 حرف.")]
    public string? Bio { get; set; }

    [StringLength(500, ErrorMessage = "يجب ألا يتجاوز رابط معرض الأعمال 500 حرف.")]
    public string? PortfolioUrl { get; set; }

    public string? InstructorId { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(PortfolioUrl))
        {
            yield break;
        }

        var trimmed = PortfolioUrl.Trim();
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) &&
            !string.IsNullOrWhiteSpace(uri.Host))
        {
            yield break;
        }

        yield return new ValidationResult(
            "أدخل رابط معرض أعمال صالحًا يبدأ بـ http أو https.",
            new[] { nameof(PortfolioUrl) });
    }
}
