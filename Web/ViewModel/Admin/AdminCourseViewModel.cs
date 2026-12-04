using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Web.DAL.Enums;

namespace Web.ViewModel.Admin
{
    public class AdminCourseViewModel : IValidatableObject
    {
        public int CourseId { get; set; }

        [Required(ErrorMessage = "عنوان الكورس مطلوب.")]
        [StringLength(100, ErrorMessage = "يجب ألا يزيد عنوان الكورس على 100 حرف.")]
        public string Title { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "يجب ألا يزيد وصف الكورس على 2000 حرف.")]
        public string? Descripation { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "اختر تصنيفاً للكورس.")]
        public int CategoryId { get; set; }

        [StringLength(100, ErrorMessage = "يجب ألا يتجاوز رابط الصورة 100 حرف.")]
        public string? ImageURL { get; set; }

        [Range(0, 1000000, ErrorMessage = "أدخل سعرًا صالحًا.")]
        public decimal Price { get; set; }

        [Range(0, 1000000, ErrorMessage = "أدخل سعر خصم صالحًا.")]
        public decimal? DiscountPrice { get; set; }

        public string CategoryName { get; set; } = string.Empty;
        public int LessonCount { get; set; }
        public bool IsPublished { get; set; }
        public ContentApprovalStatus ApprovalStatus { get; set; }
        public string? RejectionReason { get; set; }

        [BindNever]
        public List<SelectListItem> Categories { get; set; } = new();

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (string.IsNullOrWhiteSpace(ImageURL))
            {
                yield break;
            }

            var value = ImageURL.Trim();
            if (Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
                !string.IsNullOrWhiteSpace(uri.Host))
            {
                yield break;
            }

            if (value.StartsWith("/", StringComparison.Ordinal) &&
                !value.StartsWith("//", StringComparison.Ordinal) &&
                !value.Contains('\\'))
            {
                yield break;
            }

            yield return new ValidationResult(
                "أدخل رابط صورة يبدأ بـ http أو https، أو مساراً محلياً يبدأ بشرطة مائلة واحدة (/).",
                new[] { nameof(ImageURL) });
        }
    }
}