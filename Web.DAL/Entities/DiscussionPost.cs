namespace Web.DAL.Entities;

public class DiscussionPost
{
    public int DiscussionPostId { get; set; }
    public int CourseId { get; set; }
    public int? LessonId { get; set; }
    public string AuthorId { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Body { get; set; } = null!;
    public bool IsPinned { get; set; }
    public bool IsResolved { get; set; }
    public DateTime CreatedAt { get; set; }
}
