namespace Web.DAL.Entities;

public class QuizAttempt
{
    public int QuizAttemptId { get; set; }
    public int QuizId { get; set; }
    public Quiz Quiz { get; set; } = null!;
    public int EnrollmentId { get; set; }
    public Enrollment Enrollment { get; set; } = null!;
    public int CorrectCount { get; set; }
    public int TotalCount { get; set; }
    public int ScorePercent { get; set; }
    public bool Passed { get; set; }
    public DateTime AttemptedAt { get; set; }
}
