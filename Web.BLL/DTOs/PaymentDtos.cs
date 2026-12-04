namespace Web.BLL.DTOs;

public sealed record CourseCheckoutDto(
    int CourseId,
    string CourseTitle,
    decimal CoursePrice,
    decimal DiscountAmount,
    decimal AmountDue,
    string? CouponCode,
    string? CouponError,
    string InstaPayAddress,
    string InstaPayAccountName);

public sealed record AdminPaymentDto(
    int PaymentId,
    string StudentName,
    string CourseTitle,
    decimal Amount,
    string PaymentMethod,
    string Status,
    DateTime PaymentDate,
    string? ReferenceNumber,
    string? ProofImagePath);
