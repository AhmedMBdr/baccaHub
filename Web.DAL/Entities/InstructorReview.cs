namespace Web.DAL.Entities;

public class InstructorReview
{
    public int InstructorReviewId { get; set; }
    public string InstructorId { get; set; } = null!;
    public string StudentId { get; set; } = null!;
    public int Rating { get; set; }
    public string Comment { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
