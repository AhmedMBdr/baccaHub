namespace Web.ViewModel
{
    public class DashboardViewModel
    {
        public int EnrolledCourseCount { get; set; }
        public int CompletedLessonCount { get; set; }
        public decimal OverallProgressPercentage { get; set; }
        public IReadOnlyList<DashboardCourseViewModel> Courses { get; set; } = Array.Empty<DashboardCourseViewModel>();
    }

    public class DashboardCourseViewModel
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int LessonCount { get; set; }
        public int CompletedLessonCount { get; set; }
        public decimal ProgressPercentage { get; set; }
        public string ProgressWidth { get; set; } = "0%";
        public int? ContinueLessonId { get; set; }
        public int? NextLessonId { get; set; }
        public string? NextLessonTitle { get; set; }
        public Web.BLL.DTOs.DashboardNextAction NextAction { get; set; }
    }
}