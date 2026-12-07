namespace Web.DAL.Entities;

public class QuizAnswer
{
    public int QuizAnswerId { get; set; }
    public int QuizQuestionId { get; set; }
    public QuizQuestion Question { get; set; } = null!;
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int OrderNumber { get; set; }
}
