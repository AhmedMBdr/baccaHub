using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface ICertificateService
{
    Task<CertificateViewDto?> EnsureIssuedAsync(int enrollmentId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<CertificateSummaryDto>> GetForStudentAsync(string userId, CancellationToken cancellationToken = default);
    Task<CertificateViewDto?> GetForViewerAsync(string userId, bool isAdmin, string? code, CancellationToken cancellationToken = default);
    Task<CertificateViewDto?> GetByCodeAsync(string? code, CancellationToken cancellationToken = default);
}
