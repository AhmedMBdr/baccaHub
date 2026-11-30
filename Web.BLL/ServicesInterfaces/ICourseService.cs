using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces
{
    public interface ICourseService
    {
        Task<IReadOnlyList<CourseDto>> GetCatalogAsync(CancellationToken cancellationToken = default);
        Task<CourseDetailsDto?> GetDetailsAsync(int courseId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CourseDto>> GetAllForAdminAsync(CancellationToken cancellationToken = default);
        Task<CourseDto?> GetForEditAsync(int id, CancellationToken cancellationToken = default);
        Task<OperationResult> CreateAsync(CourseDto dto, string instructorId, CancellationToken cancellationToken = default);
        Task<OperationResult> UpdateAsync(int id, CourseDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> SetPublishedAsync(int id, bool isPublished, CancellationToken cancellationToken = default);
        Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
