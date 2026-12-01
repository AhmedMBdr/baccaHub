using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces
{
    public interface IReviewService
    {
        Task<CourseReviewsDto> GetForCourseAsync(int courseId, string? userId, int page, int pageSize, CancellationToken cancellationToken = default);
        Task<OperationResult> SubmitAsync(string userId, int courseId, int rating, string? comment, CancellationToken cancellationToken = default);
    }
}