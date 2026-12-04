using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface IPaymentService
{
    Task<CourseCheckoutDto?> GetCheckoutAsync(string userId, int courseId, string? couponCode, CancellationToken cancellationToken = default);
    Task<OperationResult> CompleteSimulatedPaymentAsync(string userId, int courseId, string paymentMethod, string? couponCode, CancellationToken cancellationToken = default);
    Task<OperationResult> SubmitInstaPayPaymentAsync(string userId, int courseId, string? couponCode, string referenceNumber, string proofImagePath, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminPaymentDto>> GetPendingInstaPayAsync(CancellationToken cancellationToken = default);
    Task<string?> GetInstaPayReceiptPathAsync(int paymentId, CancellationToken cancellationToken = default);
    Task<OperationResult> ReviewInstaPayAsync(string adminId, int paymentId, bool approve, string? notes, CancellationToken cancellationToken = default);
}
