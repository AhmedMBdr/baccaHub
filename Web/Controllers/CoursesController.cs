using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.BLL.ServicesInterfaces;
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

        public CoursesController(
            ICategoryService categoryService,
            ICourseService courseService,
            IEnrollmentService enrollmentService,
            ILessonProgressService lessonProgressService,
            IReviewService reviewService)
        {
            _categoryService = categoryService;
            _courseService = courseService;
            _enrollmentService = enrollmentService;
            _lessonProgressService = lessonProgressService;
            _reviewService = reviewService;
        }

        public async Task<IActionResult> Index(int? categoryId, CancellationToken cancellationToken)
        {
            var categoryDtos = await _categoryService.GetAllAsync(cancellationToken);
            var courseDtos = await _courseService.GetCatalogAsync(cancellationToken);
            var selectedCategoryId = categoryDtos.Any(category => category.CategoryId == categoryId)
                ? categoryId
                : null;
            var iconClasses = new[] { "purple", "blue", "orange", "green" };
            var coverClasses = new[] { "cover-purple", "cover-blue", "cover-orange", "cover-green", "cover-dark", "cover-pink" };

            var model = new CoursesIndexViewModel
            {
                Categories = categoryDtos.Select(category => new CategoryViewModel
                {
                    CategoryId = category.CategoryId,
                    CategoryName = category.CategoryName,
                    Descripation = category.Descripation,
                    IconClass = iconClasses[category.CategoryId % iconClasses.Length]
                }).ToList(),
                Courses = courseDtos.Select(course => new CourseCardViewModel
                {
                    CourseId = course.CourseId,
                    Title = course.Title,
                    Descripation = course.Descripation,
                    ImageURL = course.ImageURL,
                    CategoryId = course.CategoryId,
                    CategoryName = course.CategoryName,
                    LessonCount = course.LessonCount,
                    CoverClass = coverClasses[Math.Abs(course.CourseId % coverClasses.Length)]
                }).ToList(),
                SelectedCategoryId = selectedCategoryId,
                HasVisibleCourses = courseDtos.Any(course => !selectedCategoryId.HasValue || course.CategoryId == selectedCategoryId.Value)
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int? id, CancellationToken cancellationToken)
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
                Descripation = course.Descripation,
                CategoryName = course.CategoryName,
                Lessons = course.Lessons.Select(lesson => new CourseDetailsLessonViewModel
                {
                    LessonId = lesson.LessonId,
                    Title = lesson.Title,
                    OrderNumber = lesson.OrderNumber
                }).ToList()
            };

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var reviews = await _reviewService.GetForCourseAsync(course.CourseId, userId, cancellationToken);
            model.AverageRating = reviews.AverageRating;
            model.ReviewCount = reviews.ReviewCount;
            model.Reviews = reviews.Reviews.Select(review => new CourseDetailsReviewViewModel
            {
                ReviewerFullName = review.ReviewerFullName,
                Rating = review.Rating,
                Comment = review.Comment,
                CreatedAt = review.CreatedAt
            }).ToList();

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

        [Authorize]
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
                return RedirectToAction(nameof(Index));
            }

            SetMessage("تم تأكيد اشتراكك في الكورس.", true);
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize]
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
            if (result.Error == "الكورس غير متاح.")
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
