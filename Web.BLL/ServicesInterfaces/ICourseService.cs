using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces
{
    public interface ICourseService
    {
        Task<IReadOnlyList<CourseDto>> GetCatalogAsync(CancellationToken cancellationToken = default);
        Task<PagedResult<CourseDto>> SearchPublishedAsync(string? query, int? categoryId, int page, int pageSize, CancellationToken cancellationToken = default);
        Task<CourseDetailsDto?> GetDetailsAsync(int courseId, CancellationToken cancellationToken = default);
        Task<CourseDetailsDto?> GetForAdminPreviewAsync(int courseId, CancellationToken cancellationToken = default);
        Task<PagedResult<CourseDto>> GetAllForAdminAsync(int page, int pageSize, CancellationToken cancellationToken = default);
        Task<CourseDto?> GetForEditAsync(int id, CancellationToken cancellationToken = default);
        Task<PagedResult<CourseDto>> GetForInstructorAsync(string instructorId, int page, int pageSize, CancellationToken cancellationToken = default);
        Task<CourseDto?> GetForInstructorEditAsync(string instructorId, int id, CancellationToken cancellationToken = default);
        Task<OperationResult> CreateAsync(CourseDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> CreateForInstructorAsync(string instructorId, CourseDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> UpdateAsync(int id, CourseDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> UpdateForInstructorAsync(string instructorId, int id, CourseDto dto, CancellationToken cancellationToken = default);
        Task<OperationResult> SetPublishedAsync(int id, bool isPublished, CancellationToken cancellationToken = default);
        Task<OperationResult> SetPublishedForInstructorAsync(string instructorId, int id, bool isPublished, CancellationToken cancellationToken = default);
        Task<OperationResult> ApproveCourseAsync(int id, CancellationToken cancellationToken = default);
        Task<OperationResult> UnapproveCourseAsync(int id, CancellationToken cancellationToken = default);
        Task<OperationResult> RejectCourseAsync(int id, string reason, CancellationToken cancellationToken = default);
        Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default);
    }
}
