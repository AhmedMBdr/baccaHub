using Microsoft.AspNetCore.Mvc;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.Helpers;
using Web.ViewModel;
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

            var course = await _courseService.GetForEditAsync(ActorContext, courseId.Value, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            var lessons = await _lessonService.GetByCourseAsync(ActorContext, courseId.Value, cancellationToken);
            return View(new AdminLessonsIndexViewModel
            {
                CourseId = course.CourseId,
                CourseTitle = course.Title,
                Lessons = lessons.Select(lesson => ToViewModel(lesson, course.Title)).ToList()
            });
        }

        [HttpGet]
        public async Task<IActionResult> Preview(int id, CancellationToken cancellationToken)
        {
            var lesson = await _lessonService.GetForAdminPreviewAsync(id, cancellationToken);
            if (lesson is null || !lesson.CourseId.HasValue)
            {
                return NotFound();
            }

            return View("~/Views/Lessons/Details.cshtml", new LessonReadingViewModel
            {
                LessonId = lesson.LessonId,
                CourseId = lesson.CourseId.Value,
                CourseTitle = lesson.CourseTitle,
                Title = lesson.Title,
                VideoUrl = lesson.VideoUrl,
                Segments = LessonContentParser.Parse(lesson.Content),
                IsAdminPreview = true
            });
        }

        [HttpGet]
        public async Task<IActionResult> Create(int courseId, CancellationToken cancellationToken)
        {
            var course = await _courseService.GetForEditAsync(ActorContext, courseId, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            return View(new AdminLessonViewModel
            {
                CourseId = course.CourseId,
                CourseTitle = course.Title,
                OrderNumber = await _lessonService.GetNextOrderNumberAsync(ActorContext, courseId, cancellationToken)
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int courseId, AdminLessonViewModel model, CancellationToken cancellationToken)
        {
            var course = await _courseService.GetForEditAsync(ActorContext, courseId, cancellationToken);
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

            var result = await _lessonService.CreateAsync(ActorContext, ToDto(model, courseId), cancellationToken);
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
            var lesson = await _lessonService.GetForEditAsync(ActorContext, id, cancellationToken);
            if (lesson is null)
            {
                return NotFound();
            }

            var course = await _courseService.GetForEditAsync(ActorContext, lesson.CourseId, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            return View(ToViewModel(lesson, course.Title));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdminLessonViewModel model, CancellationToken cancellationToken)
        {
            var lesson = await _lessonService.GetForEditAsync(ActorContext, id, cancellationToken);
            if (lesson is null)
            {
                return NotFound();
            }

            var course = await _courseService.GetForEditAsync(ActorContext, lesson.CourseId, cancellationToken);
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

            var result = await _lessonService.UpdateAsync(ActorContext, id, ToDto(model, lesson.CourseId), cancellationToken);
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
            var lesson = await _lessonService.GetForEditAsync(ActorContext, id, cancellationToken);
            if (lesson is null)
            {
                return NotFound();
            }

            var course = await _courseService.GetForEditAsync(ActorContext, lesson.CourseId, cancellationToken);
            return course is null ? NotFound() : View(ToViewModel(lesson, course.Title));
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
        {
            var lesson = await _lessonService.GetForEditAsync(ActorContext, id, cancellationToken);
            if (lesson is null)
            {
                return NotFound();
            }

            var course = await _courseService.GetForEditAsync(ActorContext, lesson.CourseId, cancellationToken);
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

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveLesson(int id, int? courseId, CancellationToken cancellationToken)
        {
            var result = await _lessonService.ApproveLessonAsync(id, cancellationToken);
            SetModerationMessage(result, "تم اعتماد الدرس.");
            return RedirectToAction(nameof(Index), new { courseId = courseId ?? await GetCourseIdAsync(id, cancellationToken) });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectLesson(int id, string reason, int? courseId, CancellationToken cancellationToken)
        {
            var result = await _lessonService.RejectLessonAsync(id, reason, cancellationToken);
            SetModerationMessage(result, "تم رفض الدرس.");
            return RedirectToAction(nameof(Index), new { courseId = courseId ?? await GetCourseIdAsync(id, cancellationToken) });
        }

        private async Task<int?> GetCourseIdAsync(int lessonId, CancellationToken cancellationToken)
        {
            return (await _lessonService.GetForEditAsync(ActorContext, lessonId, cancellationToken))?.CourseId;
        }

        private void SetModerationMessage(Web.BLL.DTOs.OperationResult result, string successMessage)
        {
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
                result.Succeeded ? successMessage : result.Error ?? "تعذر تحديث حالة الاعتماد.";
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
                VideoUrl = dto.VideoUrl,
                OrderNumber = dto.OrderNumber,
                ApprovalStatus = dto.ApprovalStatus,
                RejectionReason = dto.RejectionReason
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
                VideoUrl = model.VideoUrl,
                OrderNumber = model.OrderNumber
            };
        }
    }
}