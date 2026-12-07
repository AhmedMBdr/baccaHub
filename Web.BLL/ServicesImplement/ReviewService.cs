using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement
{
    public class ReviewService : IReviewService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ReviewService> _logger;

        public ReviewService(AppDbContext context, ILogger<ReviewService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<CourseReviewsDto> GetForCourseAsync(int courseId, string? userId, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            (page, pageSize) = Paging.Normalize(page, pageSize);
            var reviewsQuery = _context.Reviews
                .AsNoTracking()
                .Where(review =>
                    review.CourseId == courseId &&
                    review.Course.IsPublished &&
                    review.Course.ApprovalStatus == ContentApprovalStatus.Approved);
            var reviewCount = await reviewsQuery.CountAsync(cancellationToken);
            decimal? averageRating = reviewCount == 0 ? null : await reviewsQuery
                .Select(review => (decimal?)review.Rating)
                .AverageAsync(cancellationToken);
            var totalPages = (int)Math.Ceiling(reviewCount / (double)pageSize);
            page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
            var reviewItems = await reviewsQuery
                .OrderByDescending(review => review.CreatedAt)
                .ThenByDescending(review => review.ReviewId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(review => new CourseReviewDto
                {
                    ReviewerFullName = review.User.FullName,
                    Rating = review.Rating,
                    Comment = review.Comment,
                    CreatedAt = review.CreatedAt
                })
                .ToListAsync(cancellationToken);

            OwnCourseReviewDto? ownReview = null;
            if (!string.IsNullOrWhiteSpace(userId))
            {
                ownReview = await reviewsQuery
                    .Where(review => review.UserId == userId)
                    .Select(review => new OwnCourseReviewDto
                    {
                        Rating = review.Rating,
                        Comment = review.Comment
                    })
                    .FirstOrDefaultAsync(cancellationToken);
            }

            return new CourseReviewsDto
            {
                AverageRating = averageRating.HasValue
                    ? Math.Round(averageRating.Value, 1, MidpointRounding.AwayFromZero)
                    : null,
                ReviewCount = reviewCount,
                Reviews = new PagedResult<CourseReviewDto>(reviewItems, page, pageSize, reviewCount),
                OwnReview = ownReview
            };
        }

        public async Task<OperationResult> SubmitAsync(string userId, int courseId, int rating, string? comment, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new OperationResult(false, "تعذر تحديد حساب الطالب.");
            }

            if (rating is < 1 or > 5)
            {
                return new OperationResult(false, "يجب أن يكون التقييم من 1 إلى 5.");
            }

            comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
            if (comment?.Length > 1000)
            {
                return new OperationResult(false, "يجب ألا يزيد التعليق على 1000 حرف.");
            }

            var courseIsAvailable = await _context.Courses
                .AsNoTracking()
                .AnyAsync(course =>
                    course.CourseId == courseId &&
                    course.IsPublished &&
                    course.ApprovalStatus == ContentApprovalStatus.Approved, cancellationToken);
            if (!courseIsAvailable)
            {
                return new OperationResult(false, "الكورس غير متاح.", OperationErrorCode.CourseUnavailable);
            }

            var isEnrolled = await _context.Enrollments
                .AsNoTracking()
                .AnyAsync(enrollment =>
                    enrollment.UserId == userId &&
                    enrollment.CourseId == courseId &&
                    enrollment.statues == EnrollmentStatuses.Active &&
                    enrollment.Course.IsPublished &&
                    enrollment.Course.ApprovalStatus == ContentApprovalStatus.Approved, cancellationToken);
            if (!isEnrolled)
            {
                return new OperationResult(false, "يجب الاشتراك في الكورس قبل إضافة تقييم.");
            }

            var existingReview = await _context.Reviews
                .FirstOrDefaultAsync(review => review.UserId == userId && review.CourseId == courseId, cancellationToken);
            if (existingReview is not null)
            {
                existingReview.Rating = rating;
                existingReview.Comment = comment;
                try
                {
                    await _context.SaveChangesAsync(cancellationToken);
                    return new OperationResult(true, null);
                }
                catch (DbUpdateException exception)
                {
                    _logger.LogError(exception, "Updating review failed for user {UserId} and course {CourseId}.", userId, courseId);
                    return new OperationResult(false, "تعذر حفظ التقييم الآن. حاول مرة أخرى.");
                }
            }

            var newReview = new Review
            {
                UserId = userId,
                CourseId = courseId,
                Rating = rating,
                Comment = comment,
                CreatedAt = DateTime.UtcNow
            };
            _context.Reviews.Add(newReview);

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return new OperationResult(true, null);
            }
            catch (DbUpdateException exception)
            {
                _context.Entry(newReview).State = EntityState.Detached;
                var concurrentReview = await _context.Reviews
                    .FirstOrDefaultAsync(review => review.UserId == userId && review.CourseId == courseId, cancellationToken);
                if (concurrentReview is not null)
                {
                    concurrentReview.Rating = rating;
                    concurrentReview.Comment = comment;
                    try
                    {
                        await _context.SaveChangesAsync(cancellationToken);
                        return new OperationResult(true, null);
                    }
                    catch (DbUpdateException updateException)
                    {
                        _logger.LogError(updateException, "Concurrent review update failed for user {UserId} and course {CourseId}.", userId, courseId);
                        return new OperationResult(false, "تعذر حفظ التقييم الآن. حاول مرة أخرى.");
                    }
                }

                _logger.LogError(exception, "Creating review failed for user {UserId} and course {CourseId}.", userId, courseId);
                return new OperationResult(false, "تعذر حفظ التقييم الآن. حاول مرة أخرى.");
            }
        }
    }
}