using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces
{
    public interface ILessonProgressService
    {
        Task<OperationResult> MarkCompleteAsync(string userId, int lessonId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<int>> GetCompletedLessonIdsAsync(string userId, int courseId, CancellationToken cancellationToken = default);
        Task<StudentDashboardDto> GetDashboardAsync(string userId, CancellationToken cancellationToken = default);
    }
}