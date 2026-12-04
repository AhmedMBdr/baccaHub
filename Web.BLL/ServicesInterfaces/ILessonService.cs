using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces
{
    public interface ILessonService
    {
        Task<IReadOnlyList<LessonDto>> GetByCourseForAdminAsync(int courseId, CancellationToken cancellationToken = default);
        Task<LessonDto?> GetForEditAsync(int id, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<LessonDto>> GetByCourseForInstructorAsync(string instructorId, int courseId, CancellationToken cancellationToken = default);
        Task<LessonDto?> GetForInstructorEditAsync(string instructorId, int id, CancellationToken cancellationToken = default);
        Task<LessonReadingDto> GetForReadingAsync(string userId, int lessonId, CancellationToken cancellationToken = default);
        Task<LessonReadingDto?> GetForAdminPreviewAsync(int lessonId, CancellationToken cancellationToken = default);
        Task<int> GetNextOrderNumberAsync(int courseId, CancellationToken cancellationToken = default);
        Task<int> GetNextOrderNumberForInstructorAsync(string instructorId, int courseId, CancellationToken cancellationToken = default);
        Task<OperationResult> CreateAsync(LessonDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> CreateForInstructorAsync(string instructorId, LessonDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> UpdateAsync(int id, LessonDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> UpdateForInstructorAsync(string instructorId, int id, LessonDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> ApproveLessonAsync(int id, CancellationToken cancellationToken = default);
        Task<OperationResult> RejectLessonAsync(int id, string reason, CancellationToken cancellationToken = default);
        Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}