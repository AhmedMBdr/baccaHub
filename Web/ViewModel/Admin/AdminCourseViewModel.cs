using Web.DAL.Enums;
using Web.ViewModel.Shared;

namespace Web.ViewModel.Admin
{
    /// <summary>Admin index/display row: the shared course form plus moderation state.</summary>
    public class AdminCourseViewModel : CourseFormViewModel
    {
        public string CategoryName { get; set; } = string.Empty;
        public int LessonCount { get; set; }
        public bool IsPublished { get; set; }
        public ContentApprovalStatus ApprovalStatus { get; set; }
        public string? RejectionReason { get; set; }
    }
}
