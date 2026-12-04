using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Web.BLL;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;

namespace Web.Areas.Instructor.Controllers;

public sealed class QuizzesController : InstructorControllerBase
{
    private readonly IQuizAdminService _quizService;

    public QuizzesController(IQuizAdminService quizService) => _quizService = quizService;

    [HttpGet]
    public async Task<IActionResult> Edit(int lessonId, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var quiz = await _quizService.GetForInstructorEditAsync(instructorId, lessonId, cancellationToken);
        if (quiz is null) return NotFound();
        AddQuestionIfEmpty(quiz);
        return View(quiz);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(QuizEditDto model, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var current = await _quizService.GetForInstructorEditAsync(instructorId, model.LessonId, cancellationToken);
        if (current is null) return NotFound();

        model.CourseId = current.CourseId;
        model.LessonTitle = current.LessonTitle;
        var result = await _quizService.SaveForInstructorAsync(instructorId, model, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر حفظ الاختبار.");
            AddQuestionIfEmpty(model);
            return View(model);
        }

        TempData["SuccessMessage"] = "تم حفظ الاختبار.";
        return RedirectToAction("Index", "Lessons", new { area = "Instructor", courseId = current.CourseId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int lessonId, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var quiz = await _quizService.GetForInstructorEditAsync(instructorId, lessonId, cancellationToken);
        if (quiz is null) return NotFound();

        var result = await _quizService.DeleteForInstructorAsync(instructorId, lessonId, cancellationToken);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "تم حذف الاختبار." : result.Error ?? "تعذر حذف الاختبار.";
        return RedirectToAction("Index", "Lessons", new { area = "Instructor", courseId = quiz.CourseId });
    }

    private static void AddQuestionIfEmpty(QuizEditDto model)
    {
        if (model.Questions.Count == 0)
        {
            model.Questions.Add(new QuizQuestionEditDto
            {
                Answers = new List<string> { string.Empty, string.Empty, string.Empty, string.Empty }
            });
        }
    }
}
