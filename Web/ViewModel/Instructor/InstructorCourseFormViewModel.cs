using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Web.ViewModel.Instructor;

public sealed class InstructorCourseFormViewModel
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

    [BindNever]
    public List<SelectListItem> Categories { get; set; } = new();
}

public sealed class InstructorLessonFormViewModel
{
    public int LessonId { get; set; }
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "عنوان الدرس مطلوب.")]
    [StringLength(200, ErrorMessage = "يجب ألا يزيد عنوان الدرس على 200 حرف.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "محتوى الدرس مطلوب.")]
    public string Content { get; set; } = string.Empty;

    [StringLength(200, ErrorMessage = "رابط الفيديو طويل جدًا.")]
    public string? VideoUrl { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "يجب أن يكون رقم الترتيب 1 أو أكثر.")]
    public int OrderNumber { get; set; }

    public bool IsFreePreview { get; set; }
}

public sealed class InstructorAnnouncementFormViewModel
{
    public int CourseId { get; set; }
    public int CourseAnnouncementId { get; set; }

    [Required(ErrorMessage = "عنوان الإعلان مطلوب.")]
    [StringLength(200, ErrorMessage = "يجب ألا يزيد عنوان الإعلان على 200 حرف.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "محتوى الإعلان مطلوب.")]
    [StringLength(8000, ErrorMessage = "يجب ألا يزيد محتوى الإعلان على 8000 حرف.")]
    public string Body { get; set; } = string.Empty;
}
