using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces
{
    public interface ILessonService
    {
        Task<IReadOnlyList<LessonDto>> GetByCourseAsync(ActorContext actor, int courseId, CancellationToken cancellationToken = default);
        Task<LessonDto?> GetForEditAsync(ActorContext actor, int id, CancellationToken cancellationToken = default);
        Task<LessonReadingDto> GetForReadingAsync(string userId, int lessonId, CancellationToken cancellationToken = default);
        Task<LessonReadingDto?> GetForAdminPreviewAsync(int lessonId, CancellationToken cancellationToken = default);
        Task<int> GetNextOrderNumberAsync(ActorContext actor, int courseId, CancellationToken cancellationToken = default);
        Task<OperationResult> CreateAsync(ActorContext actor, LessonDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> UpdateAsync(ActorContext actor, int id, LessonDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> ApproveLessonAsync(int id, CancellationToken cancellationToken = default);
        Task<OperationResult> RejectLessonAsync(int id, string reason, CancellationToken cancellationToken = default);
        Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
