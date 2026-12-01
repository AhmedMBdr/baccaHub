using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.Helpers;
using Web.ViewModel;

namespace Web.Controllers
{
    [Authorize(Roles = Web.BLL.AppRoles.Student)]
    public class LessonsController : Controller
    {
        private readonly ILessonService _lessonService;
        private readonly ILessonProgressService _lessonProgressService;

        public LessonsController(ILessonService lessonService, ILessonProgressService lessonProgressService)
        {
            _lessonService = lessonService;
            _lessonProgressService = lessonProgressService;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Challenge();
            }

            var lesson = await _lessonService.GetForReadingAsync(userId, id, cancellationToken);
            if (lesson.Status == LessonReadingStatus.NotFound)
            {
                return NotFound();
            }

            if (lesson.Status == LessonReadingStatus.NotEnrolled)
            {
                SetMessage("اشترك في الكورس لقراءة دروسه.", false);
                return lesson.CourseId.HasValue
                    ? RedirectToAction("Details", "Courses", new { id = lesson.CourseId.Value })
                    : RedirectToAction("Index", "Courses");
            }

            return View(new LessonReadingViewModel
            {
                LessonId = lesson.LessonId,
                CourseId = lesson.CourseId!.Value,
                CourseTitle = lesson.CourseTitle,
                Title = lesson.Title,
                VideoUrl = lesson.VideoUrl,
                Segments = LessonContentParser.Parse(lesson.Content),
                PreviousLessonId = lesson.PreviousLessonId,
                NextLessonId = lesson.NextLessonId,
                IsCompleted = lesson.IsCompleted,
                HasQuiz = lesson.HasQuiz,
                QuizPassed = lesson.QuizPassed
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Complete(int id, CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                SetMessage("تعذر تحديد حساب الطالب.", false);
                return RedirectToAction("Index", "Courses");
            }

            var result = await _lessonProgressService.MarkCompleteAsync(userId, id, cancellationToken);
            if (result.Succeeded)
            {
                SetMessage("تم إكمال الدرس.", true);
                return RedirectToAction(nameof(Details), new { id });
            }

            SetMessage(result.Error ?? "تعذر تسجيل إكمال الدرس.", false);
            var lesson = await _lessonService.GetForReadingAsync(userId, id, cancellationToken);
            if (lesson.Status == LessonReadingStatus.NotEnrolled && lesson.CourseId.HasValue)
            {
                return RedirectToAction("Details", "Courses", new { id = lesson.CourseId.Value });
            }

            return lesson.Status == LessonReadingStatus.NotFound
                ? RedirectToAction("Index", "Courses")
                : RedirectToAction(nameof(Details), new { id });
        }

        private void SetMessage(string message, bool succeeded)
        {
            TempData["Message"] = message;
            TempData["MessageType"] = succeeded ? "success" : "error";
        }
    }
}