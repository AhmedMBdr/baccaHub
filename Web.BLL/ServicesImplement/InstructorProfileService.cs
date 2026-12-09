using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement;

public sealed class InstructorProfileService : IInstructorProfileService
{
    private const int ReviewsPerPage = 10;
    private readonly AppDbContext _context;
    private readonly ILogger<InstructorProfileService> _logger;

    public InstructorProfileService(AppDbContext context, ILogger<InstructorProfileService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<InstructorProfileDto?> GetProfileAsync(
        string instructorId,
        int reviewPage,
        CancellationToken cancellationToken = default)
    {
        // Check if user is an instructor by role (matching original IsInstructorAsync)
        var isInstructor = await _context.Users
            .AsNoTracking()
            .Where(user => user.Id == instructorId && user.IsActive)
            .AnyAsync(user => _context.UserRoles.Any(userRole =>
                userRole.UserId == user.Id &&
                _context.Roles.Any(role => role.Id == userRole.RoleId && role.Name == AppRoles.Instructor)),
                cancellationToken);
        
        if (!isInstructor) return null;

        var instructor = await _context.Users
            .AsNoTracking()
            .Where(user => user.Id == instructorId && user.IsActive)
            .Select(user => new
            {
                user.Id,
                user.FullName,
                user.Bio,
                user.Headline,
                user.PortfolioUrl
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (instructor is null) return null;

        var courseReviews = await _context.Courses
            .AsNoTracking()
            .Where(course =>
                course.InstructorId == instructorId &&
                course.IsPublished &&
                course.ApprovalStatus == ContentApprovalStatus.Approved)
            .OrderBy(course => course.Title)
            .Select(course => new
            {
                course.CourseId,
                course.Title,
                ReviewCount = course.Reviews.Count,
                RatingTotal = course.Reviews.Sum(review => review.Rating)
            })
            .ToListAsync(cancellationToken);

        var courseReviewCount = courseReviews.Sum(course => course.ReviewCount);
        var courseRatingTotal = courseReviews.Sum(course => course.RatingTotal);

        var reviewsQuery =
            from review in _context.InstructorReviews.AsNoTracking()
            join student in _context.Users.AsNoTracking() on review.StudentId equals student.Id
            where review.InstructorId == instructorId
            orderby review.CreatedAt descending, review.InstructorReviewId descending
            select new
            {
                student.FullName,
                review.Rating,
                review.Comment,
                review.CreatedAt
            };

        var reviewCount = await reviewsQuery.CountAsync(cancellationToken);
        var totalReviewPages = Math.Max(1, (int)Math.Ceiling(reviewCount / (double)ReviewsPerPage));
        reviewPage = Math.Clamp(reviewPage, 1, totalReviewPages);
        var publicReviews = await reviewsQuery
            .Skip((reviewPage - 1) * ReviewsPerPage)
            .Take(ReviewsPerPage)
            .ToListAsync(cancellationToken);

        InstructorReviewFormDto? reviewForm = null;
        var viewerId = ""; // We can't access User here, so review form logic stays in controller
        // The controller will determine if the current user can review

        var coursesDto = courseReviews.Select(course => new InstructorPublicCourseDto(
            course.CourseId,
            course.Title,
            course.ReviewCount == 0
                ? null
                : Math.Round((decimal)course.RatingTotal / course.ReviewCount, 1, MidpointRounding.AwayFromZero),
            course.ReviewCount)).ToList();

        var instructorReviewsDto = publicReviews.Select(review => new InstructorPublicReviewDto(
            GetReviewerDisplayName(review.FullName),
            review.Rating,
            review.Comment,
            review.CreatedAt)).ToList();

        return new InstructorProfileDto(
            instructor.Id,
            instructor.FullName,
            instructor.Bio,
            instructor.Headline,
            GetSafePortfolioUrl(instructor.PortfolioUrl),
            courseReviewCount == 0
                ? null
                : Math.Round((decimal)courseRatingTotal / courseReviewCount, 1, MidpointRounding.AwayFromZero),
            courseReviewCount,
            coursesDto,
            instructorReviewsDto,
            reviewPage,
            totalReviewPages,
            reviewPage > 1,
            reviewPage < totalReviewPages,
            reviewForm);
    }

    public async Task<OperationResult> SubmitReviewAsync(
        string studentId,
        string instructorId,
        int rating,
        string comment,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(studentId))
        {
            return new OperationResult(false, "تعذر تحديد حساب الطالب.");
        }

        if (string.IsNullOrWhiteSpace(instructorId))
        {
            return new OperationResult(false, "تعذر تحديد حساب المدرب.");
        }

        if (rating < 1 || rating > 5)
        {
            return new OperationResult(false, "يجب أن يكون التقييم بين 1 و 5.");
        }

        if (string.IsNullOrWhiteSpace(comment) || comment.Length > 1000)
        {
            return new OperationResult(false, "التعليق مطلوب ويجب ألا يتجاوز 1000 حرف.");
        }

        // Check if instructor exists and has Instructor role
        var isInstructor = await _context.Users
            .AsNoTracking()
            .Where(user => user.Id == instructorId && user.IsActive)
            .AnyAsync(user => _context.UserRoles.Any(userRole =>
                userRole.UserId == user.Id &&
                _context.Roles.Any(role => role.Id == userRole.RoleId && role.Name == AppRoles.Instructor)),
                cancellationToken);
        if (!isInstructor)
        {
            return new OperationResult(false, "المدرب غير موجود.");
        }

        // Check if student has active enrollment in instructor's course
        var hasActiveEnrollment = await _context.Enrollments
            .AsNoTracking()
            .AnyAsync(enrollment =>
                enrollment.UserId == studentId &&
                enrollment.statues == EnrollmentStatuses.Active &&
                enrollment.Course.InstructorId == instructorId,
                cancellationToken);
        if (!hasActiveEnrollment)
        {
            return new OperationResult(false, "يجب أن تكون مسجلاً في أحد كورسات هذا المدرب لتقييمه.");
        }

        var existingReview = await _context.InstructorReviews
            .SingleOrDefaultAsync(
                review => review.InstructorId == instructorId && review.StudentId == studentId,
                cancellationToken);

        if (existingReview is null)
        {
            _context.InstructorReviews.Add(new InstructorReview
            {
                InstructorId = instructorId,
                StudentId = studentId,
                Rating = rating,
                Comment = comment.Trim(),
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            existingReview.Rating = rating;
            existingReview.Comment = comment.Trim();
        }

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Instructor review submission failed for student {StudentId} and instructor {InstructorId}.", studentId, instructorId);
            return new OperationResult(false, "تعذر حفظ التقييم الآن. حاول مرة أخرى.");
        }
    }

    public async Task<InstructorSettingsDto?> GetSettingsAsync(string instructorId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(instructorId)) return null;

        var isInstructor = await _context.Users
            .AsNoTracking()
            .Where(user => user.Id == instructorId && user.IsActive)
            .AnyAsync(user => _context.UserRoles.Any(userRole =>
                userRole.UserId == user.Id &&
                _context.Roles.Any(role => role.Id == userRole.RoleId && role.Name == AppRoles.Instructor)),
                cancellationToken);
        if (!isInstructor) return null;

        return await _context.Users
            .AsNoTracking()
            .Where(user => user.Id == instructorId && user.IsActive)
            .Select(user => new InstructorSettingsDto(user.Headline, user.Bio, user.PortfolioUrl))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<OperationResult> UpdateSettingsAsync(
        string instructorId,
        UpdateInstructorSettingsDto dto,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(instructorId))
        {
            return new OperationResult(false, "تعذر تحديد حساب المدرب.");
        }

        var headline = string.IsNullOrWhiteSpace(dto.Headline) ? null : dto.Headline.Trim();
        if (headline?.Length > 150)
        {
            return new OperationResult(false, "يجب ألا يتجاوز العنوان التعريفي 150 حرفًا.");
        }

        var bio = string.IsNullOrWhiteSpace(dto.Bio) ? null : dto.Bio.Trim();
        if (bio?.Length > 1500)
        {
            return new OperationResult(false, "يجب ألا تتجاوز النبذة التعريفية 1500 حرف.");
        }

        string? portfolioUrl = null;
        if (!string.IsNullOrWhiteSpace(dto.PortfolioUrl))
        {
            var trimmedUrl = dto.PortfolioUrl.Trim();
            if (trimmedUrl.Length > 500)
            {
                return new OperationResult(false, "يجب ألا يتجاوز رابط معرض الأعمال 500 حرف.");
            }

            portfolioUrl = GetSafePortfolioUrl(trimmedUrl);
            if (portfolioUrl is null)
            {
                return new OperationResult(false, "أدخل رابط معرض أعمال يبدأ بـ http أو https.");
            }
        }

        var user = await _context.Users
            .Where(u => u.Id == instructorId && u.IsActive)
            .SingleOrDefaultAsync(cancellationToken);
        if (user is null)
        {
            return new OperationResult(false, "المدرب غير موجود.");
        }

        user.Headline = headline;
        user.Bio = bio;
        user.PortfolioUrl = portfolioUrl;

        await _context.SaveChangesAsync(cancellationToken);
        return new OperationResult(true, null);
    }

    private static string? GetSafePortfolioUrl(string? value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
               (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri.ToString()
            : null;
    }

    private static string GetReviewerDisplayName(string fullName)
    {
        var trimmedName = fullName.Trim();
        var separator = trimmedName.IndexOf(' ');
        return separator < 0 ? trimmedName : trimmedName[..separator];
    }
}