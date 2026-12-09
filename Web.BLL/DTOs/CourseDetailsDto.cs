namespace Web.BLL.DTOs
{
    public class CourseDetailsDto
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ImageURL { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal? DiscountPrice { get; set; }
        public bool IsPaid => Price > 0m;
        public decimal EffectivePrice => IsPaid && DiscountPrice is > 0m && DiscountPrice < Price ? DiscountPrice.Value : Price;
        public string? InstructorId { get; set; }
        public string? InstructorName { get; set; }
        public decimal? InstructorAverageRating { get; set; }
        public int InstructorReviewCount { get; set; }
        public IReadOnlyList<CourseLessonDto> Lessons { get; set; } = Array.Empty<CourseLessonDto>();
    }

    public class CourseLessonDto
    {
        public int LessonId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int OrderNumber { get; set; }
    }
}