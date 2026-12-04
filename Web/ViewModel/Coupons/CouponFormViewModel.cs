using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Web.ViewModel.Coupons;

public sealed class CouponFormViewModel
{
    [Required(ErrorMessage = "اكتب رمز الكوبون.")]
    [StringLength(30, MinimumLength = 3, ErrorMessage = "يجب أن يكون رمز الكوبون بين 3 و30 حرفًا.")]
    [RegularExpression(@"^[A-Za-z0-9_-]+$", ErrorMessage = "استخدم حروفًا إنجليزية وأرقامًا وشرطتين فقط: - و_.")]
    public string Code { get; set; } = string.Empty;

    [Range(typeof(decimal), "1", "100", ErrorMessage = "أدخل نسبة خصم بين 1 و100.")]
    public decimal DiscountPercentage { get; set; }

    public int? CourseId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "أدخل عدد استخدامات صالحًا.")]
    public int MaxUses { get; set; }

    [DataType(DataType.DateTime, ErrorMessage = "أدخل تاريخ انتهاء صالحًا.")]
    public DateTime ExpiresAt { get; set; }

    public IReadOnlyList<SelectListItem> Courses { get; set; } = Array.Empty<SelectListItem>();
}
