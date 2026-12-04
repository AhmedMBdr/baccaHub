namespace Web.BLL.DTOs;

public sealed class CourseAnnouncementDto
{
    public int CourseAnnouncementId { get; set; }
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
