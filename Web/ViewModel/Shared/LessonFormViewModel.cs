using System.ComponentModel.DataAnnotations;

namespace Web.ViewModel.Shared
{
    public class LessonFormViewModel
    {
        public int LessonId { get; set; }
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;

        [Required(ErrorMessage = "عنوان الدرس مطلوب.")]
        [StringLength(200, ErrorMessage = "يجب ألا يزيد عنوان الدرس على 200 حرف.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "محتوى الدرس مطلوب.")]
        public string Content { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "رابط الفيديو طويل جدًا.")]
        public string? VideoUrl { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "يجب أن يكون رقم الدرس 1 أو أكبر.")]
        public int OrderNumber { get; set; }

        public bool IsFreePreview { get; set; }
    }
}
