using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.BLL;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;

namespace Web.Controllers;

[Authorize(Roles = AppRoles.Student)]
public sealed class QuizzesController : Controller
{
    private readonly IQuizService _quizService;

    public QuizzesController(IQuizService quizService) => _quizService = quizService;

    [HttpGet]
    public async Task<IActionResult> Take(int lessonId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        var result = await _quizService.GetForTakingAsync(userId, lessonId, cancellationToken);
        if (result.Status == QuizAccessStatus.NotFound) return NotFound();
        if (result.Status == QuizAccessStatus.NotEnrolled)
        {
            TempData["Message"] = "اشترك في الكورس لقراءة دروسه.";
            TempData["MessageType"] = "error";
            return RedirectToAction("Details", "Courses", new { id = result.CourseId });
        }
        if (result.Status == QuizAccessStatus.NoQuiz)
            return RedirectToAction("Details", "Lessons", new { id = lessonId });
        return View(result.Quiz);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(QuizSubmissionDto submission, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        var result = await _quizService.SubmitAsync(userId, submission, cancellationToken);
        if (!result.Succeeded || result.Result is null)
        {
            TempData["Message"] = result.Error ?? "تعذر إرسال إجابات الاختبار.";
            TempData["MessageType"] = "error";
            return RedirectToAction(nameof(Take), new { lessonId = submission.LessonId });
        }
        return View("Result", result.Result);
    }
}
