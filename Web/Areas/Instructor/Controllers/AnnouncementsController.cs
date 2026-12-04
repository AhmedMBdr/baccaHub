using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel.Instructor;

namespace Web.Areas.Instructor.Controllers;

public sealed class AnnouncementsController : InstructorControllerBase
{
    private readonly ICourseService _courseService;
    private readonly ICourseAnnouncementService _announcementService;

    public AnnouncementsController(ICourseService courseService, ICourseAnnouncementService announcementService)
    {
        _courseService = courseService;
        _announcementService = announcementService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int courseId, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var course = await _courseService.GetForInstructorEditAsync(instructorId, courseId, cancellationToken);
        if (course is null) return NotFound();
        ViewBag.Course = course;
        return View(await _announcementService.GetForInstructorAsync(instructorId, courseId, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Create(int courseId, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var course = await _courseService.GetForInstructorEditAsync(instructorId, courseId, cancellationToken);
        if (course is null) return NotFound();
        ViewBag.Course = course;
        return View(new InstructorAnnouncementFormViewModel { CourseId = courseId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int courseId, InstructorAnnouncementFormViewModel model, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var course = await _courseService.GetForInstructorEditAsync(instructorId, courseId, cancellationToken);
        if (course is null) return NotFound();
        ViewBag.Course = course;
        model.CourseId = courseId;
        if (!ModelState.IsValid) return View(model);

        var result = await _announcementService.CreateForInstructorAsync(
            instructorId, courseId, model.Title, model.Body, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر إنشاء الإعلان.");
            return View(model);
        }

        TempData["SuccessMessage"] = "تم إنشاء الإعلان.";
        return RedirectToAction(nameof(Index), new { courseId });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var announcement = await _announcementService.GetForInstructorEditAsync(instructorId, id, cancellationToken);
        if (announcement is null) return NotFound();
        return View(new InstructorAnnouncementFormViewModel
        {
            CourseId = announcement.CourseId,
            CourseAnnouncementId = announcement.CourseAnnouncementId,
            Title = announcement.Title,
            Body = announcement.Body
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, InstructorAnnouncementFormViewModel model, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var announcement = await _announcementService.GetForInstructorEditAsync(instructorId, id, cancellationToken);
        if (announcement is null) return NotFound();
        model.CourseId = announcement.CourseId;
        model.CourseAnnouncementId = id;
        if (!ModelState.IsValid) return View(model);

        var result = await _announcementService.UpdateForInstructorAsync(
            instructorId, id, model.Title, model.Body, cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر تحديث الإعلان.");
            return View(model);
        }

        TempData["SuccessMessage"] = "تم تحديث الإعلان.";
        return RedirectToAction(nameof(Index), new { courseId = announcement.CourseId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var announcement = await _announcementService.GetForInstructorEditAsync(instructorId, id, cancellationToken);
        if (announcement is null) return NotFound();

        var result = await _announcementService.DeleteForInstructorAsync(instructorId, id, cancellationToken);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "تم حذف الإعلان." : result.Error ?? "تعذر حذف الإعلان.";
        return RedirectToAction(nameof(Index), new { courseId = announcement.CourseId });
    }
}
