using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.BLL;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel;

namespace Web.Controllers;

public sealed class InstructorsController : Controller
{
    private readonly IInstructorProfileService _instructorProfileService;

    public InstructorsController(IInstructorProfileService instructorProfileService)
    {
        _instructorProfileService = instructorProfileService;
    }

    [HttpGet]
    public async Task<IActionResult> Profile(string id, int reviewPage = 1, CancellationToken cancellationToken = default)
    {
        var profile = await _instructorProfileService.GetProfileAsync(id, reviewPage, cancellationToken);
        if (profile is null) return NotFound();

        // Add review form for eligible students (matching original behavior)
        InstructorReviewFormViewModel? reviewForm = null;
        var viewerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (User.IsInRole(AppRoles.Student) && !string.IsNullOrWhiteSpace(viewerId))
        {
            var enrollmentService = HttpContext.RequestServices.GetRequiredService<IEnrollmentService>();
            var hasEnrollment = await enrollmentService.HasActiveEnrollmentWithInstructorAsync(viewerId, id, cancellationToken);
            if (hasEnrollment)
            {
                reviewForm = new InstructorReviewFormViewModel();
            }
        }

        return View("Profile", ToViewModel(profile, reviewForm));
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

        if (!ModelState.IsValid)
        {
            var profile = await _instructorProfileService.GetProfileAsync(id, 1, cancellationToken);
            if (profile is null) return NotFound();
            return View("Profile", ToViewModel(profile, model));
        }

        var result = await _instructorProfileService.SubmitReviewAsync(
            studentId, id, model.Rating, model.Comment.Trim(), cancellationToken);

        if (!result.Succeeded)
        {
            // Map specific errors to ModelState for form-field validation display
            if (result.Error?.Contains("تقييم") == true || result.Error?.Contains("rating") == true)
                ModelState.AddModelError(nameof(model.Rating), result.Error);
            else if (result.Error?.Contains("تعليق") == true || result.Error?.Contains("comment") == true)
                ModelState.AddModelError(nameof(model.Comment), result.Error);
            else if (result.Error?.Contains("مدرب") == true)
                ModelState.AddModelError(string.Empty, result.Error); // "Instructor not found"
            else if (result.Error?.Contains("مسجل") == true)
                ModelState.AddModelError(string.Empty, result.Error); // "Not enrolled"
            else
                ModelState.AddModelError(string.Empty, result.Error ?? "تعذر حفظ التقييم.");

            var profile = await _instructorProfileService.GetProfileAsync(id, 1, cancellationToken);
            if (profile is null) return NotFound();
            return View("Profile", ToViewModel(profile, model));
        }

        TempData["SuccessMessage"] = "تم حفظ تقييمك للمدرب.";
        return RedirectToAction(nameof(Profile), new { id });
    }

    private static InstructorProfileViewModel ToViewModel(InstructorProfileDto dto, InstructorReviewFormViewModel? reviewForm = null)
    {
        return new InstructorProfileViewModel
        {
            InstructorId = dto.InstructorId,
            FullName = dto.FullName,
            Bio = dto.Bio,
            Headline = dto.Headline,
            PortfolioUrl = dto.PortfolioUrl,
            Courses = dto.Courses.Select(c => new InstructorPublicCourseViewModel
            {
                CourseId = c.CourseId,
                Title = c.Title,
                ReviewCount = c.ReviewCount,
                AverageRating = c.AverageRating
            }).ToList(),
            AverageCourseRating = dto.AverageCourseRating,
            CourseReviewCount = dto.CourseReviewCount,
            InstructorReviews = dto.InstructorReviews.Select(r => new InstructorPublicReviewViewModel
            {
                ReviewerDisplayName = r.ReviewerDisplayName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            }).ToList(),
            ReviewPage = dto.ReviewPage,
            ReviewTotalPages = dto.ReviewTotalPages,
            ReviewForm = reviewForm
        };
    }
}
