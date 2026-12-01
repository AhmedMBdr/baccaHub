using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface IQuizService
{
    Task<QuizTakeResult> GetForTakingAsync(string userId, int lessonId, CancellationToken cancellationToken = default);
    Task<QuizSubmissionResult> SubmitAsync(string userId, QuizSubmissionDto submission, CancellationToken cancellationToken = default);
}
