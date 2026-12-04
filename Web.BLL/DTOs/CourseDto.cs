using Web.DAL.Enums;

namespace Web.BLL.DTOs
{
    public class CourseDto
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Descripation { get; set; }
        public string? ImageURL { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int LessonCount { get; set; }
        public decimal? AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public decimal Price { get; set; }
        public decimal? DiscountPrice { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsPublished { get; set;}
        public ContentApprovalStatus ApprovalStatus { get; set; }
        public string? RejectionReason { get; set; }
    }
}
