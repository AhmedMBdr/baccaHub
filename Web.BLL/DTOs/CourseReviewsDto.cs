namespace Web.BLL.DTOs
{
    public class CourseReviewsDto
    {
        public decimal? AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public IReadOnlyList<CourseReviewDto> Reviews { get; set; } = Array.Empty<CourseReviewDto>();
        public OwnCourseReviewDto? OwnReview { get; set; }
    }

    public class CourseReviewDto
    {
        public string ReviewerFullName { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class OwnCourseReviewDto
    {
        public int Rating { get; set; }
        public string? Comment { get; set; }
    }
}