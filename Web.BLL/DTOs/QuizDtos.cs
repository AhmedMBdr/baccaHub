namespace Web.BLL.DTOs;

public sealed class QuizEditDto
{
    public int LessonId { get; set; }
    public int CourseId { get; set; }
    public string LessonTitle { get; set; } = string.Empty;
    public List<QuizQuestionEditDto> Questions { get; set; } = new();
}

public sealed class QuizQuestionEditDto
{
    public string Text { get; set; } = string.Empty;
    public List<string> Answers { get; set; } = new();
    public int CorrectIndex { get; set; }
}

public enum QuizAccessStatus { Ok, NotFound, NotEnrolled, NoQuiz }

public sealed class QuizTakeResult
{
    public QuizAccessStatus Status { get; set; }
    public int? CourseId { get; set; }
    public QuizTakeDto? Quiz { get; set;}
}

public sealed class QuizTakeDto
{
    public int QuizId { get; set; }
    public int LessonId { get; set; }
    public string LessonTitle { get; set; } = string.Empty;
    public int CourseId { get; set; }
    public int PassingPercent { get; set; }
    public List<QuizTakeQuestionDto> Questions { get; set; } = new();
}

public sealed class QuizTakeQuestionDto
{
    public int QuestionId { get; set; }
    public string Text { get; set; } = string.Empty;
    public List<QuizTakeAnswerDto> Answers { get; set; } = new();
}

public sealed class QuizTakeAnswerDto
{
    public int AnswerId { get; set; }
    public string Text { get; set; } = string.Empty;
}

public sealed class QuizSubmissionDto
{
    public int LessonId { get; set; }
    public Dictionary<int, int> Selected { get; set; } = new();
}

public sealed class QuizSubmissionResult
{
    public bool Succeeded { get; set; }
    public string? Error { get; set; }
    public QuizResultDto? Result { get; set; }
}

public sealed class QuizResultDto
{
    public int LessonId { get; set; }
    public int CourseId { get; set; }
    public int CorrectCount { get; set; }
    public int TotalCount { get; set; }
    public int ScorePercent { get; set; }
    public int PassingPercent { get; set; }
    public bool Passed { get; set; }
    public bool LessonCompleted { get; set; }
    public List<QuizResultQuestionDto> Questions { get; set; } = new();
}

public sealed class QuizResultQuestionDto
{
    public string Text { get; set; } = string.Empty;
    public List<QuizResultAnswerDto> Answers { get; set; } = new();
}

public sealed class QuizResultAnswerDto
{
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public bool IsSelected { get; set; }
}
