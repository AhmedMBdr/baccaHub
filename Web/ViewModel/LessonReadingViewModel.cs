using Web.Helpers;

namespace Web.ViewModel
{
    public class LessonReadingViewModel
    {
        public int LessonId { get; set; }
        public int CourseId { get; set; }
        public string CourseTitle { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? VideoUrl { get; set; }
        public IReadOnlyList<LessonContentSegment> Segments { get; set; } = Array.Empty<LessonContentSegment>();
        public int? PreviousLessonId { get; set; }
        public int? NextLessonId { get; set; }
        public bool IsCompleted { get; set; }
        public bool HasQuiz { get; set; }
        public bool QuizPassed { get; set; }
        public bool IsAdminPreview { get; set; }
    }
}