using Web.DAL.Enums;
using Web.ViewModel.Shared;

namespace Web.ViewModel.Admin
{
    /// <summary>Admin index/display row: the shared lesson form plus moderation state.</summary>
    public class AdminLessonViewModel : LessonFormViewModel
    {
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
