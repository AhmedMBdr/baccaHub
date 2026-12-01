namespace Web.BLL.DTOs
{
    public enum LessonReadingStatus
    {
        NotFound,
        NotEnrolled,
        Ok
    }

    public class LessonReadingDto
    {
        public LessonReadingStatus Status { get; set; }
        public int? CourseId { get; set; }
        public int LessonId { get; set; }
        public int OrderNumber { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string? VideoUrl { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public int? PreviousLessonId { get; set; }
        public int? NextLessonId { get; set; }
        public bool IsCompleted { get; set; }
        public bool HasQuiz { get; set; }
        public bool QuizPassed { get; set; }
    }
}