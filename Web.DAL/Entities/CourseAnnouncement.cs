namespace Web.DAL.Entities;

public class CourseAnnouncement
{
    public int CourseAnnouncementId { get; set; }
    public int CourseId { get; set; }
    public string InstructorId { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Body { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
