using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel.Instructor;

namespace Web.Areas.Instructor.Controllers;

public sealed class LessonsController : InstructorControllerBase
{
    private readonly ICourseService _courseService;
    private readonly ILessonService _lessonService;

    public LessonsController(ICourseService courseService, ILessonService lessonService)
    {
        _courseService = courseService;
        _lessonService = lessonService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int courseId, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var course = await _courseService.GetForInstructorEditAsync(instructorId, courseId, cancellationToken);
        if (course is null) return NotFound();

        ViewBag.Course = course;
        return View(await _lessonService.GetByCourseForInstructorAsync(instructorId, courseId, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int courseId, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var course = await _courseService.GetForInstructorEditAsync(instructorId, courseId, cancellationToken);
        if (course is null) return NotFound();
        return View(new InstructorLessonFormViewModel
        {
            CourseId = course.CourseId,
            CourseTitle = course.Title,
            OrderNumber = await _lessonService.GetNextOrderNumberForInstructorAsync(instructorId, courseId, cancellationToken)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int courseId, InstructorLessonFormViewModel model, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var course = await _courseService.GetForInstructorEditAsync(instructorId, courseId, cancellationToken);
        if (course is null) return NotFound();

        model.CourseId = courseId;
        model.CourseTitle = course.Title;
        if (!ModelState.IsValid) return View(model);
        var result = await _lessonService.CreateForInstructorAsync(instructorId, ToDto(model), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر إنشاء الدرس.");
            return View(model);
        }

        TempData["SuccessMessage"] = "تم إنشاء الدرس.";
        return RedirectToAction(nameof(Index), new { courseId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var lesson = await _lessonService.GetForInstructorEditAsync(instructorId, id, cancellationToken);
        if (lesson is null) return NotFound();
        var course = await _courseService.GetForInstructorEditAsync(instructorId, lesson.CourseId, cancellationToken);
        if (course is null) return NotFound();
        return View(ToViewModel(lesson, course.Title));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, InstructorLessonFormViewModel model, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var lesson = await _lessonService.GetForInstructorEditAsync(instructorId, id, cancellationToken);
        if (lesson is null) return NotFound();
        var course = await _courseService.GetForInstructorEditAsync(instructorId, lesson.CourseId, cancellationToken);
        if (course is null) return NotFound();

        model.LessonId = id;
        model.CourseId = lesson.CourseId;
        model.CourseTitle = course.Title;
        if (!ModelState.IsValid) return View(model);
        var result = await _lessonService.UpdateForInstructorAsync(instructorId, id, ToDto(model), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر تحديث الدرس.");
            return View(model);
        }

        TempData["SuccessMessage"] = "تم تحديث الدرس.";
        return RedirectToAction(nameof(Index), new { courseId = lesson.CourseId });
    }

    private static InstructorLessonFormViewModel ToViewModel(LessonDto dto, string courseTitle) => new()
    {
        LessonId = dto.LessonId,
        CourseId = dto.CourseId,
        CourseTitle = courseTitle,
        Title = dto.Title,
        Content = dto.Content,
        VideoUrl = dto.VideoUrl,
        OrderNumber = dto.OrderNumber,
        IsFreePreview = dto.IsFreePreview
    };

    private static LessonDto ToDto(InstructorLessonFormViewModel model) => new()
    {
        LessonId = model.LessonId,
        CourseId = model.CourseId,
        Title = model.Title,
        Content = model.Content,
        VideoUrl = model.VideoUrl,
        OrderNumber = model.OrderNumber,
        IsFreePreview = model.IsFreePreview
    };
}
