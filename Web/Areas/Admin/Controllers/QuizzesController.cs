using Microsoft.AspNetCore.Mvc;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;

namespace Web.Areas.Admin.Controllers;

public sealed class QuizzesController : AdminControllerBase
{
    private readonly IQuizAdminService _quizService;

    public QuizzesController(IQuizAdminService quizService) => _quizService = quizService;

    [HttpGet]
    public async Task<IActionResult> Edit(int lessonId, CancellationToken cancellationToken)
    {
        var quiz = await _quizService.GetForEditAsync(ActorContext, lessonId, cancellationToken);
        if (quiz is null) return NotFound();
        if (quiz.Questions.Count == 0)
        {
            quiz.Questions.Add(new QuizQuestionEditDto
            {
                Answers = new List<string> { string.Empty, string.Empty, string.Empty, string.Empty }
            });
        }
        return View(quiz);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(QuizEditDto model, CancellationToken cancellationToken)
    {
        var current = await _quizService.GetForEditAsync(ActorContext, model.LessonId, cancellationToken);
        if (current is null) return NotFound();
        model.LessonTitle = current.LessonTitle;
        model.CourseId = current.CourseId;
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "تحقق من بيانات الاختبار.";
            return View(model);
        }

        var result = await _quizService.SaveAsync(ActorContext, model, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر حفظ الاختبار.");
            if (model.Questions.Count == 0)
                model.Questions.Add(new QuizQuestionEditDto { Answers = new List<string> { string.Empty, string.Empty } });
            return View(model);
        }

        TempData["SuccessMessage"] = "تم حفظ الاختبار.";
        return RedirectToAction("Index", "Lessons", new { area = "Admin", courseId = current.CourseId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int lessonId, CancellationToken cancellationToken)
    {
        var lesson = await _quizService.GetForEditAsync(ActorContext, lessonId, cancellationToken);
        if (lesson is null) return NotFound();
        var result = await _quizService.DeleteAsync(ActorContext, lessonId, cancellationToken);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] = result.Succeeded ? "تم حذف الاختبار." : result.Error;
        return RedirectToAction("Index", "Lessons", new { area = "Admin", courseId = lesson.CourseId });
    }
}
