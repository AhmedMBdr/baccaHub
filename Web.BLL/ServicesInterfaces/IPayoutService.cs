using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface IPayoutService
{
    Task<InstructorEarningsDto?> GetEarningsAsync(string instructorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PayoutRequestDto>> GetForInstructorAsync(string instructorId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<PayoutRequestDto>> GetPendingAsync(CancellationToken cancellationToken = default);
    Task<OperationResult> RequestAsync(string instructorId, decimal amount, string payoutMethod, string accountDetails, CancellationToken cancellationToken = default);
    Task<OperationResult> MarkTransferredAsync(int payoutRequestId, string reference, string? notes, CancellationToken cancellationToken = default);
}
