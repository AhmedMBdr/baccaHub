using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces
{
    public interface IEnrollmentService
    {
        Task<bool> IsEnrolledAsync(string userId, int courseId, CancellationToken cancellationToken = default);
        Task<OperationResult> EnrollAsync(string userId, int courseId, CancellationToken cancellationToken = default);
        Task<bool> HasActiveEnrollmentWithInstructorAsync(string studentId, string instructorId, CancellationToken cancellationToken = default);
    }
}