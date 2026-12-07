using Microsoft.Extensions.Logging;
using Web.BLL.ServicesInterfaces;

namespace Web.BLL;

/// <summary>Issues a certificate without letting a failure break the caller's save.</summary>
internal static class CertificateTrigger
{
    public static async Task TryIssueAsync(
        ICertificateService certificateService,
        ILogger logger,
        int enrollmentId,
        CancellationToken cancellationToken)
    {
        try
        {
            await certificateService.EnsureIssuedAsync(enrollmentId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            logger.LogError(exception, "Issuing a certificate for enrollment {EnrollmentId} failed.", enrollmentId);
        }
    }
}
