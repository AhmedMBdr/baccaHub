using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface IQuizAdminService
{
    Task<QuizEditDto?> GetForEditAsync(ActorContext actor, int lessonId, CancellationToken cancellationToken = default);
    Task<OperationResult> SaveAsync(ActorContext actor, QuizEditDto dto, CancellationToken cancellationToken = default);
    Task<OperationResult> DeleteAsync(ActorContext actor, int lessonId, CancellationToken cancellationToken = default);
}
