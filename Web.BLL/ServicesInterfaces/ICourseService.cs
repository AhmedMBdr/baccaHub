using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces
{
    public interface ICourseService
    {
        Task<IReadOnlyList<CourseDto>> GetCatalogAsync(CancellationToken cancellationToken = default);
        Task<PagedResult<CourseDto>> SearchPublishedAsync(string? query, int? categoryId, int page, int pageSize, string? sort = null, string? priceFilter = null, CancellationToken cancellationToken = default);
        Task<CourseDetailsDto?> GetDetailsAsync(int courseId, CancellationToken cancellationToken = default);
        Task<CourseDetailsDto?> GetForAdminPreviewAsync(int courseId, CancellationToken cancellationToken = default);
        Task<PagedResult<CourseDto>> GetAllForAdminAsync(int page, int pageSize, CancellationToken cancellationToken = default);
        Task<CourseDto?> GetForEditAsync(ActorContext actor, int id, CancellationToken cancellationToken = default);
        Task<PagedResult<CourseDto>> GetForInstructorAsync(string instructorId, int page, int pageSize, CancellationToken cancellationToken = default);
        Task<OperationResult> CreateAsync(ActorContext actor, CourseDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> UpdateAsync(ActorContext actor, int id, CourseDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> SetPublishedAsync(ActorContext actor, int id, bool isPublished, CancellationToken cancellationToken = default);
        Task<OperationResult> ApproveCourseAsync(int id, CancellationToken cancellationToken = default);
        Task<OperationResult> UnapproveCourseAsync(int id, CancellationToken cancellationToken = default);
        Task<OperationResult> RejectCourseAsync(int id, string reason, CancellationToken cancellationToken = default);
        Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
