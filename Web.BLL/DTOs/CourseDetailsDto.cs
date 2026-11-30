namespace Web.BLL.DTOs
{
    public class CourseDetailsDto
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Descripation { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public IReadOnlyList<CourseLessonDto> Lessons { get; set; } = Array.Empty<CourseLessonDto>();
    }

    public class CourseLessonDto
    {
        public int LessonId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int OrderNumber { get; set; }
    }
}