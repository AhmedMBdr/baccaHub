using Web.DAL.Enums;

namespace Web.BLL.DTOs;

public sealed record InstructorEarningsDto(
    decimal GrossEarnings,
    decimal PlatformCommission,
    decimal NetEarnings,
    decimal ReservedPayouts,
    decimal AvailableBalance,
    decimal AppliedCommissionPercentage,
    decimal MinimumPayoutAmount);

public sealed record PayoutRequestDto(
    int PayoutRequestId,
    string InstructorId,
    decimal Amount,
    string PayoutMethod,
    string AccountDetails,
    PayoutStatus Status,
    DateTime RequestedAt,
    string? AdminTransactionRef,
    string? AdminNotes,
    string? InstructorName = null);
