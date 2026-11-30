namespace Web.BLL.DTOs
{
    public sealed record OperationResult(bool Succeeded, string? Error);
}