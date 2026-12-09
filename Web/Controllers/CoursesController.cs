using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.Helpers;
using Web.ViewModel;

namespace Web.Controllers
{
    public class CoursesController : Controller
    {
        private readonly ICategoryService _categoryService;
        private readonly ICourseService _courseService;
        private readonly IEnrollmentService _enrollmentService;
        private readonly ILessonProgressService _lessonProgressService;
        private readonly IReviewService _reviewService;
        private readonly ICourseAnnouncementService? _announcementService;

        public CoursesController(
            ICategoryService categoryService,
            ICourseService courseService,
            IEnrollmentService enrollmentService,
            ILessonProgressService lessonProgressService,
            IReviewService reviewService,
            ICourseAnnouncementService? announcementService = null)
        {
            _categoryService = categoryService;
            _courseService = courseService;
            _enrollmentService = enrollmentService;
            _lessonProgressService = lessonProgressService;
            _reviewService = reviewService;
            _announcementService = announcementService;
        }

        public async Task<IActionResult> Index(string? q, int? categoryId, string? sort, string? price, int page = 1, int pageSize = 12, CancellationToken cancellationToken = default)
        {
            var categoryDtos = await _categoryService.GetAllAsync(cancellationToken);
            var selectedCategoryId = categoryDtos.Any(category => category.CategoryId == categoryId) ? categoryId : null;
            q = q?.Trim();
            if (q?.Length > 100) q = q[..100];
            var sortOrder = sort is "rating" or "price_asc" or "price_desc" ? sort : "newest";
            var priceFilter = price is "free" or "paid" ? price : "all";
            var result = await _courseService.SearchPublishedAsync(q, selectedCategoryId, page, pageSize, sortOrder, priceFilter, cancellationToken);

            return View(new CoursesIndexViewModel
            {
                Categories = categoryDtos.Select(category => new CategoryViewModel
                {
                    CategoryId = category.CategoryId,
                    CategoryName = category.CategoryName,
                    Description = category.Description,
                    IconClass = CourseCardStyles.IconClass(category.CategoryId)
                }).ToList(),
                Courses = result.Items.Select(course => new CourseCardViewModel
                {
                    CourseId = course.CourseId,
                    Title = course.Title,
                    Description = course.Description,
                    ImageURL = course.ImageURL,
                    CategoryId = course.CategoryId,
                    CategoryName = course.CategoryName,
                    LessonCount = course.LessonCount,
                    AverageRating = course.AverageRating,
                    ReviewCount = course.ReviewCount,
                    Price = course.Price,
                    DiscountPrice = course.DiscountPrice,
                    CoverClass = CourseCardStyles.CoverClass(course.CourseId)
                }).ToList(),
                SelectedCategoryId = selectedCategoryId,
                SearchQuery = q,
                PriceFilter = priceFilter,
                SortOrder = sortOrder,
                Page = result.Page,
                PageSize = result.PageSize,
                TotalCount = result.TotalCount,
                TotalPages = result.TotalPages,
                HasPrevious = result.HasPrevious,
                HasNext = result.HasNext,
                HasVisibleCourses = result.TotalCount > 0
            });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int? id, int reviewPage = 1, int pageSize = 12, CancellationToken cancellationToken = default)
        {
            if (!id.HasValue)
            {
                return NotFound();
            }

            var course = await _courseService.GetDetailsAsync(id.Value, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            var model = new CourseDetailsViewModel
            {
                CourseId = course.CourseId,
                Title = course.Title,
                Description = course.Description,
                ImageURL = Web.BLL.ImageUrl.Normalize(course.ImageURL),
                CategoryName = course.CategoryName,
                Price = course.Price,
                DiscountPrice = course.DiscountPrice,
                InstructorId = course.InstructorId,
                InstructorName = course.InstructorName,
                InstructorAverageRating = course.InstructorAverageRating,
                InstructorReviewCount = course.InstructorReviewCount,
                Lessons = course.Lessons.Select(lesson => new CourseDetailsLessonViewModel
                {
                    LessonId = lesson.LessonId,
                    Title = lesson.Title,
                    OrderNumber = lesson.OrderNumber
                }).ToList()
            };

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (_announcementService is not null)
            {
                var announcements = await _announcementService.GetPublishedForCourseAsync(course.CourseId, cancellationToken);
                model.Announcements = announcements.Select(a => new CourseDetailsAnnouncementViewModel
                {
                    Title = a.Title,
                    Body = a.Body,
                    CreatedAt = a.CreatedAt
                }).ToList();
            }

            var reviews = await _reviewService.GetForCourseAsync(course.CourseId, userId, reviewPage, pageSize, cancellationToken);
            model.AverageRating = reviews.AverageRating;
            model.ReviewCount = reviews.ReviewCount;
            model.Reviews = reviews.Reviews.Items.Select(review => new CourseDetailsReviewViewModel
            {
                ReviewerFullName = review.ReviewerFullName,
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            }).ToList();
            model.ReviewPage = reviews.Reviews.Page;
            model.ReviewPageSize = reviews.Reviews.PageSize;
            model.ReviewTotalPages = reviews.Reviews.TotalPages;
            model.ReviewHasPrevious = reviews.Reviews.HasPrevious;
            model.ReviewHasNext = reviews.Reviews.HasNext;

            if (!string.IsNullOrWhiteSpace(userId))
            {
                model.IsEnrolled = await _enrollmentService.IsEnrolledAsync(userId, course.CourseId, cancellationToken);
                if (model.IsEnrolled)
                {
                    model.ReviewForm = new CourseReviewFormViewModel
                    {
                        Rating = reviews.OwnReview?.Rating ?? 0,
                        Comment = reviews.OwnReview?.Comment
                    };
                }

                if (model.IsEnrolled)
                {
                    var completedLessonIds = (await _lessonProgressService.GetCompletedLessonIdsAsync(userId, course.CourseId, cancellationToken)).ToHashSet();
                    foreach (var lesson in model.Lessons)
                    {
                        lesson.IsCompleted = completedLessonIds.Contains(lesson.LessonId);
                    }

                    model.ContinueLessonId = model.Lessons.FirstOrDefault(lesson => !lesson.IsCompleted)?.LessonId
                        ?? model.Lessons.FirstOrDefault()?.LessonId;
                }
            }

            return View(model);
        }

        [Authorize(Roles = Web.BLL.AppRoles.Student)]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Enroll(int id, CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                SetMessage("تعذر تحديد حساب الطالب.", false);
                return RedirectToAction(nameof(Index));
            }

            var result = await _enrollmentService.EnrollAsync(userId, id, cancellationToken);
            if (!result.Succeeded)
            {
                SetMessage(result.Error ?? "تعذر الاشتراك في الكورس.", false);
                return result.ErrorCode == OperationErrorCode.CourseUnavailable
                    ? RedirectToAction(nameof(Index))
                    : RedirectToAction(nameof(Details), new { id });
            }

            SetMessage("تم تأكيد اشتراكك في الكورس.", true);
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize(Roles = Web.BLL.AppRoles.Student)]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Review(int id, CourseReviewFormViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                var error = ModelState.Values
                    .SelectMany(value => value.Errors)
                    .Select(value => value.ErrorMessage)
                    .FirstOrDefault(message => !string.IsNullOrWhiteSpace(message)) ?? "تحقق من بيانات التقييم.";
                SetMessage(error, false);
                return await _courseService.GetDetailsAsync(id, cancellationToken) is null
                    ? RedirectToAction(nameof(Index))
                    : RedirectToAction(nameof(Details), new { id });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                SetMessage("تعذر تحديد حساب الطالب.", false);
                return RedirectToAction(nameof(Index));
            }

            var result = await _reviewService.SubmitAsync(userId, id, model.Rating, model.Comment, cancellationToken);
            SetMessage(result.Succeeded ? "تم حفظ تقييمك." : result.Error ?? "تعذر حفظ التقييم.", result.Succeeded);
            if (result.ErrorCode == OperationErrorCode.CourseUnavailable)
            {
                return RedirectToAction(nameof(Index));
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        private void SetMessage(string message, bool succeeded)
        {
            TempData["Message"] = message;
            TempData["MessageType"] = succeeded ? "success" : "error";
        }
    }
}
