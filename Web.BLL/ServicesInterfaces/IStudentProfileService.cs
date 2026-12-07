using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface IStudentProfileService
{
    Task<StudentProfileDto?> GetStudentProfileAsync(
        string studentId,
        bool includeEmail,
        CancellationToken cancellationToken = default);
}