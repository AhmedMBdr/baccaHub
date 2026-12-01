using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel;

namespace Web.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        private readonly ILessonProgressService _lessonProgressService;

        public DashboardController(ILessonProgressService lessonProgressService)
        {
            _lessonProgressService = lessonProgressService;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var dashboard = await _lessonProgressService.GetDashboardAsync(userId, cancellationToken);
            return View(new DashboardViewModel
            {
                EnrolledCourseCount = dashboard.EnrolledCourseCount,
                CompletedLessonCount = dashboard.CompletedLessonCount,
                OverallProgressPercentage = dashboard.OverallProgressPercentage,
                Courses = dashboard.Courses.Select(course => new DashboardCourseViewModel
                {
                    CourseId = course.CourseId,
                    Title = course.Title,
                    CategoryName = course.CategoryName,
                    LessonCount = course.LessonCount,
                    CompletedLessonCount = course.CompletedLessonCount,
                    ProgressPercentage = course.ProgressPercentage,
                    ProgressWidth = $"{course.ProgressPercentage.ToString(System.Globalization.CultureInfo.InvariantCulture)}%",
                    ContinueLessonId = course.ContinueLessonId,
                    NextLessonId = course.NextLessonId,
                    NextLessonTitle = course.NextLessonTitle,
                    NextAction = course.NextAction
                }).ToList()
            });
        }
    }
}
