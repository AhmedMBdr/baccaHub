using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface IInstructorProfileService
{
    Task<InstructorProfileDto?> GetProfileAsync(string instructorId, int reviewPage, CancellationToken cancellationToken = default);
    Task<OperationResult> SubmitReviewAsync(string studentId, string instructorId, int rating, string comment, CancellationToken cancellationToken = default);
}