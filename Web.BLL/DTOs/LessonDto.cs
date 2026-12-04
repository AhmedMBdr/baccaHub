using Web.DAL.Enums;

namespace Web.BLL.DTOs
{
    public class LessonDto
    {
        public int LessonId { get; set; }
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public string? VideoUrl { get; set; }
        public int OrderNumber { get; set;}
        public bool IsFreePreview { get; set; }
        public ContentApprovalStatus ApprovalStatus { get; set; }
        public string? RejectionReason { get; set; }
    }
}