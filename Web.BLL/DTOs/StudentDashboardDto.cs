namespace Web.BLL.DTOs
{
    public class StudentDashboardDto
    {
        public int EnrolledCourseCount { get; set; }
        public int CompletedLessonCount { get; set; }
        public decimal OverallProgressPercentage { get; set; }
        public IReadOnlyList<StudentDashboardCourseDto> Courses { get; set; } = Array.Empty<StudentDashboardCourseDto>();
    }

    public class StudentDashboardCourseDto
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int LessonCount { get; set; }
        public int CompletedLessonCount { get; set; }
        public decimal ProgressPercentage { get; set; }
        public int? ContinueLessonId { get; set; }
    }
}