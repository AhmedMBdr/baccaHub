namespace Web.BLL;

public static class QuizRules
{
    public const int PassingPercent = 70;
    public const int MinQuestions = 1;
    public const int MaxQuestions = 50;
    public const int MinAnswers = 2;
    public const int MaxAnswers = 6;
    public const int MaxQuestionLength = 1000;
    public const int MaxAnswerLength = 500;

    public static int ScorePercent(int correct, int total) => total <= 0 ? 0 : correct * 100 / total;
    public static bool IsPassing(int percent) => percent >= PassingPercent;
}
