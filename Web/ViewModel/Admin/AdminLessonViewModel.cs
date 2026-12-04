using System.ComponentModel.DataAnnotations;
using Web.DAL.Enums;

namespace Web.ViewModel.Admin
{
    public class AdminLessonViewModel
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

        [Range(1, int.MaxValue, ErrorMessage = "يجب أن يكون رقم الترتيب 1 أو أكثر.")]
        public int OrderNumber { get; set; }
        public ContentApprovalStatus ApprovalStatus { get; set; }
        public string? RejectionReason { get; set; }
    }

    public class AdminLessonsIndexViewModel
    {
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public IReadOnlyList<AdminLessonViewModel> Lessons { get; set; } = Array.Empty<AdminLessonViewModel>();
    }
}