using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface IQuizAdminService
{
    Task<QuizEditDto?> GetForEditAsync(int lessonId, CancellationToken cancellationToken = default);
    Task<QuizEditDto?> GetForInstructorEditAsync(string instructorId, int lessonId, CancellationToken cancellationToken = default);
    Task<OperationResult> SaveAsync(QuizEditDto dto, CancellationToken cancellationToken = default);
    Task<OperationResult> SaveForInstructorAsync(string instructorId, QuizEditDto dto, CancellationToken cancellationToken = default);
    Task<OperationResult> DeleteAsync(int lessonId, CancellationToken cancellationToken = default);
    Task<OperationResult> DeleteForInstructorAsync(string instructorId, int lessonId, CancellationToken cancellationToken = default);
}
