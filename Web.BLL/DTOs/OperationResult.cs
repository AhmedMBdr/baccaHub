namespace Web.BLL.DTOs
{
    public enum OperationErrorCode
    {
        None,
        CourseUnavailable
    }

    public sealed record OperationResult(bool Succeeded, string? Error, OperationErrorCode ErrorCode = OperationErrorCode.None);
}
