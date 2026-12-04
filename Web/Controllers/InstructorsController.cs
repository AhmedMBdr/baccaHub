using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.BLL;
using Web.DAL.Context;
using Web.DAL.Entites;
using Web.DAL.Enums;
using Web.ViewModel;

namespace Web.Controllers;

public sealed class InstructorsController : Controller
{
    private const int ReviewsPerPage = 10;
    private readonly EcommerceDbContext _db;

    public InstructorsController(EcommerceDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Profile(string id, int reviewPage = 1, CancellationToken cancellationToken = default)
    {
        var profile = await GetProfileAsync(id, reviewPage, cancellationToken);
        return profile is null ? NotFound() : View("Profile", profile);
    }

    [HttpPost]
    [Authorize(Roles = AppRoles.Student)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitReview(
        string id,
        InstructorReviewFormViewModel model,
        CancellationToken cancellationToken)
    {
        var studentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(studentId) || !User.IsInRole(AppRoles.Student))
            return Forbid();

        if (!await IsInstructorAsync(id, cancellationToken))
            return NotFound();

        if (!await HasActiveEnrollmentAsync(studentId, id, cancellationToken))
            return Forbid();

        if (!ModelState.IsValid)
        {
            var profile = await GetProfileAsync(id, 1, cancellationToken);
            if (profile is null) return NotFound();
            profile.ReviewForm = model;
            return View("Profile", profile);
        }

        var existingReview = await _db.InstructorReviews
            .SingleOrDefaultAsync(
                review => review.InstructorId == id && review.StudentId == studentId,
                cancellationToken);
        if (existingReview is null)
        {
            _db.InstructorReviews.Add(new InstructorReview
            {
                InstructorId = id,
                StudentId = studentId,
                Rating = model.Rating,
                Comment = model.Comment.Trim(),
                CreatedAt = DateTime.UtcNow
            });
        }
        else
        {
            existingReview.Rating = model.Rating;
            existingReview.Comment = model.Comment.Trim();
        }

        await _db.SaveChangesAsync(cancellationToken);
        TempData["SuccessMessage"] = "تم حفظ تقييمك للمدرب.";
        return RedirectToAction(nameof(Profile), new { id });
    }

    private async Task<InstructorProfileViewModel?> GetProfileAsync(
        string instructorId,
        int reviewPage,
        CancellationToken cancellationToken)
    {
        var instructor = await _db.Users
            .AsNoTracking()
            .Where(user => user.Id == instructorId && user.IsActive)
            .Where(user => _db.UserRoles.Any(userRole =>
                userRole.UserId == user.Id &&
                _db.Roles.Any(role => role.Id == userRole.RoleId && role.Name == AppRoles.Instructor)))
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

        var courseReviews = await _db.Courses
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
            from review in _db.InstructorReviews.AsNoTracking()
            join student in _db.Users.AsNoTracking() on review.StudentId equals student.Id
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

        InstructorReviewFormViewModel? reviewForm = null;
        var viewerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (User.IsInRole(AppRoles.Student) &&
            !string.IsNullOrWhiteSpace(viewerId) &&
            await HasActiveEnrollmentAsync(viewerId, instructorId, cancellationToken))
        {
            reviewForm = new InstructorReviewFormViewModel();
        }

        return new InstructorProfileViewModel
        {
            InstructorId = instructor.Id,
            FullName = instructor.FullName,
            Bio = instructor.Bio,
            Headline = instructor.Headline,
            PortfolioUrl = GetSafePortfolioUrl(instructor.PortfolioUrl),
            Courses = courseReviews.Select(course => new InstructorPublicCourseViewModel
            {
                CourseId = course.CourseId,
                Title = course.Title,
                ReviewCount = course.ReviewCount,
                AverageRating = course.ReviewCount == 0
                    ? null
                    : Math.Round((decimal)course.RatingTotal / course.ReviewCount, 1, MidpointRounding.AwayFromZero)
            }).ToList(),
            AverageCourseRating = courseReviewCount == 0
                ? null
                : Math.Round((decimal)courseRatingTotal / courseReviewCount, 1, MidpointRounding.AwayFromZero),
            CourseReviewCount = courseReviewCount,
            InstructorReviews = publicReviews.Select(review => new InstructorPublicReviewViewModel
            {
                ReviewerDisplayName = GetReviewerDisplayName(review.FullName),
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            }).ToList(),
            ReviewPage = reviewPage,
            ReviewTotalPages = totalReviewPages,
            ReviewForm = reviewForm
        };
    }

    private Task<bool> IsInstructorAsync(string instructorId, CancellationToken cancellationToken) =>
        _db.Users
            .AsNoTracking()
            .Where(user => user.Id == instructorId && user.IsActive)
            .AnyAsync(user => _db.UserRoles.Any(userRole =>
                userRole.UserId == user.Id &&
                _db.Roles.Any(role => role.Id == userRole.RoleId && role.Name == AppRoles.Instructor)),
                cancellationToken);

    private Task<bool> HasActiveEnrollmentAsync(
        string studentId,
        string instructorId,
        CancellationToken cancellationToken) =>
        _db.Enrollments
            .AsNoTracking()
            .AnyAsync(enrollment =>
                enrollment.UserId == studentId &&
                enrollment.statues == EnrollmentStatuses.Active &&
                enrollment.Course.InstructorId == instructorId,
                cancellationToken);

    private static string? GetSafePortfolioUrl(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri.ToString()
            : null;

    private static string GetReviewerDisplayName(string fullName)
    {
        var trimmedName = fullName.Trim();
        var separator = trimmedName.IndexOf(' ');
        return separator < 0 ? trimmedName : trimmedName[..separator];
    }
}
