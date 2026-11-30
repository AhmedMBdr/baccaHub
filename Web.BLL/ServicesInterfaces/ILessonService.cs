using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces
{
    public interface ILessonService
    {
        Task<IReadOnlyList<LessonDto>> GetByCourseForAdminAsync(int courseId, CancellationToken cancellationToken = default);
        Task<LessonDto?> GetForEditAsync(int id, CancellationToken cancellationToken = default);
        Task<LessonReadingDto> GetForReadingAsync(string userId, int lessonId, CancellationToken cancellationToken = default);
        Task<int> GetNextOrderNumberAsync(int courseId, CancellationToken cancellationToken = default);
        Task<OperationResult> CreateAsync(LessonDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> UpdateAsync(int id, LessonDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}