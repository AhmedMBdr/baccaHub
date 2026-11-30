using Microsoft.AspNetCore.Mvc;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.Helpers;
using Web.ViewModel.Admin;

namespace Web.Areas.Admin.Controllers
{
    public class LessonsController : AdminControllerBase
    {
        private readonly ILessonService _lessonService;
        private readonly ICourseService _courseService;

        public LessonsController(ILessonService lessonService, ICourseService courseService)
        {
            _lessonService = lessonService;
            _courseService = courseService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? courseId, CancellationToken cancellationToken)
        {
            if (!courseId.HasValue)
            {
                return RedirectToAction("Index", "Courses");
            }

            var course = await _courseService.GetForEditAsync(courseId.Value, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            var lessons = await _lessonService.GetByCourseForAdminAsync(courseId.Value, cancellationToken);
            return View(new AdminLessonsIndexViewModel
            {
                CourseId = course.CourseId,
                CourseTitle = course.Title,
                Lessons = lessons.Select(lesson => ToViewModel(lesson, course.Title)).ToList()
            });
        }

        [HttpGet]
        public IActionResult EditorDraft(int? courseId)
        {
            ViewData["CourseId"] = courseId;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Create(int courseId, CancellationToken cancellationToken)
        {
            var course = await _courseService.GetForEditAsync(courseId, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            return View(new AdminLessonViewModel
            {
                CourseId = course.CourseId,
                CourseTitle = course.Title,
                OrderNumber = await _lessonService.GetNextOrderNumberAsync(courseId, cancellationToken)
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int courseId, AdminLessonViewModel model, CancellationToken cancellationToken)
        {
            var course = await _courseService.GetForEditAsync(courseId, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            model.CourseId = course.CourseId;
            model.CourseTitle = course.Title;
            model.Content = LessonContentParser.NormalizeForStorage(model.Content);
            if (string.IsNullOrWhiteSpace(model.Content) && ModelState[nameof(model.Content)]?.Errors.Count is not > 0)
            {
                ModelState.AddModelError(nameof(model.Content), "محتوى الدرس مطلوب.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _lessonService.CreateAsync(ToDto(model, courseId), cancellationToken);
            if (!result.Succeeded)
            {
                if (result.Error == "الكورس غير موجود.")
                {
                    return NotFound();
                }

                ModelState.AddModelError(string.Empty, result.Error ?? "تعذر إنشاء الدرس.");
                return View(model);
            }

            TempData["SuccessMessage"] = "تم إنشاء الدرس بنجاح.";
            return RedirectToAction(nameof(Index), new { courseId });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var lesson = await _lessonService.GetForEditAsync(id, cancellationToken);
            if (lesson is null)
            {
                return NotFound();
            }

            var course = await _courseService.GetForEditAsync(lesson.CourseId, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            return View(ToViewModel(lesson, course.Title));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdminLessonViewModel model, CancellationToken cancellationToken)
        {
            var lesson = await _lessonService.GetForEditAsync(id, cancellationToken);
            if (lesson is null)
            {
                return NotFound();
            }

            var course = await _courseService.GetForEditAsync(lesson.CourseId, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            model.LessonId = id;
            model.CourseId = lesson.CourseId;
            model.CourseTitle = course.Title;
            model.Content = LessonContentParser.NormalizeForStorage(model.Content);
            if (string.IsNullOrWhiteSpace(model.Content) && ModelState[nameof(model.Content)]?.Errors.Count is not > 0)
            {
                ModelState.AddModelError(nameof(model.Content), "محتوى الدرس مطلوب.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _lessonService.UpdateAsync(id, ToDto(model, lesson.CourseId), cancellationToken);
            if (!result.Succeeded)
            {
                if (result.Error == "الدرس غير موجود.")
                {
                    return NotFound();
                }

                ModelState.AddModelError(string.Empty, result.Error ?? "تعذر تحديث الدرس.");
                return View(model);
            }

            TempData["SuccessMessage"] = "تم تحديث الدرس بنجاح.";
            return RedirectToAction(nameof(Index), new { courseId = lesson.CourseId });
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var lesson = await _lessonService.GetForEditAsync(id, cancellationToken);
            if (lesson is null)
            {
                return NotFound();
            }

            var course = await _courseService.GetForEditAsync(lesson.CourseId, cancellationToken);
            return course is null ? NotFound() : View(ToViewModel(lesson, course.Title));
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
        {
            var lesson = await _lessonService.GetForEditAsync(id, cancellationToken);
            if (lesson is null)
            {
                return NotFound();
            }

            var course = await _courseService.GetForEditAsync(lesson.CourseId, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            var model = ToViewModel(lesson, course.Title);
            if (!ModelState.IsValid)
            {
                return View("Delete", model);
            }

            var result = await _lessonService.DeleteAsync(id, cancellationToken);
            if (!result.Succeeded)
            {
                if (result.Error == "الدرس غير موجود.")
                {
                    return NotFound();
                }

                ModelState.AddModelError(string.Empty, result.Error ?? "تعذر حذف الدرس.");
                return View("Delete", model);
            }

            TempData["SuccessMessage"] = "تم حذف الدرس بنجاح.";
            return RedirectToAction(nameof(Index), new { courseId = lesson.CourseId });
        }

        private static AdminLessonViewModel ToViewModel(LessonDto dto, string courseTitle)
        {
            return new AdminLessonViewModel
            {
                LessonId = dto.LessonId,
                CourseId = dto.CourseId,
                CourseTitle = courseTitle,
                Title = dto.Title,
                Content = dto.Content,
                OrderNumber = dto.OrderNumber
            };
        }

        private static LessonDto ToDto(AdminLessonViewModel model, int courseId)
        {
            return new LessonDto
            {
                LessonId = model.LessonId,
                CourseId = courseId,
                Title = model.Title,
                Content = model.Content,
                OrderNumber = model.OrderNumber
            };
        }
    }
}