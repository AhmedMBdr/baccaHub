namespace Web.DAL.Entities;

public class DiscussionReply
{
    public int DiscussionReplyId { get; set; }
    public int DiscussionPostId { get; set; }
    public string AuthorId { get; set; } = null!;
    public string Body { get; set; } = null!;
    public bool IsAcceptedAnswer { get; set; }
    public DateTime CreatedAt { get; set; }
}
