using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface ICourseAnnouncementService
{
    Task<IReadOnlyList<CourseAnnouncementDto>> GetForInstructorAsync(string instructorId, int courseId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CourseAnnouncementDto>> GetPublishedForCourseAsync(int courseId, CancellationToken cancellationToken = default);
    Task<CourseAnnouncementDto?> GetForInstructorEditAsync(string instructorId, int id, CancellationToken cancellationToken = default);
    Task<OperationResult> CreateForInstructorAsync(string instructorId, int courseId, string title, string body, CancellationToken cancellationToken = default);
    Task<OperationResult> UpdateForInstructorAsync(string instructorId, int id, string title, string body, CancellationToken cancellationToken = default);
    Task<OperationResult> DeleteForInstructorAsync(string instructorId, int id, CancellationToken cancellationToken = default);
}
