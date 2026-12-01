using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces
{
    public interface ICourseService
    {
        Task<IReadOnlyList<CourseDto>> GetCatalogAsync(CancellationToken cancellationToken = default);
        Task<PagedResult<CourseDto>> SearchPublishedAsync(string? query, int? categoryId, int page, int pageSize, CancellationToken cancellationToken = default);
        Task<CourseDetailsDto?> GetDetailsAsync(int courseId, CancellationToken cancellationToken = default);
        Task<PagedResult<CourseDto>> GetAllForAdminAsync(int page, int pageSize, CancellationToken cancellationToken = default);
        Task<CourseDto?> GetForEditAsync(int id, CancellationToken cancellationToken = default);
        Task<OperationResult> CreateAsync(CourseDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> UpdateAsync(int id, CourseDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> SetPublishedAsync(int id, bool isPublished, CancellationToken cancellationToken = default);
        Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
