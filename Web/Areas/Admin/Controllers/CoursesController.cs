using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel;
using Web.ViewModel.Admin;

namespace Web.Areas.Admin.Controllers
{
    public class CoursesController : AdminControllerBase
    {
        private readonly ICourseService _courseService;
        private readonly ICategoryService _categoryService;

        public CoursesController(ICourseService courseService, ICategoryService categoryService)
        {
            _courseService = courseService;
            _categoryService = categoryService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, int pageSize = 12, CancellationToken cancellationToken = default)
        {
            var result = await _courseService.GetAllForAdminAsync(page, pageSize, cancellationToken);
            return View(new AdminCoursesIndexViewModel
            {
                Courses = result.Items.Select(ToViewModel).ToList(),
                Page = result.Page,
                TotalPages = result.TotalPages,
                HasPrevious = result.HasPrevious,
                HasNext = result.HasNext,
                TotalCount = result.TotalCount
            });
        }

        [HttpGet]
        public async Task<IActionResult> Preview(int id, CancellationToken cancellationToken)
        {
            var course = await _courseService.GetForAdminPreviewAsync(id, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            return View("~/Views/Courses/Details.cshtml", new CourseDetailsViewModel
            {
                CourseId = course.CourseId,
                Title = course.Title,
                Description = course.Description,
                CategoryName = course.CategoryName,
                IsAdminPreview = true,
                Lessons = course.Lessons.Select(lesson => new CourseDetailsLessonViewModel
                {
                    LessonId = lesson.LessonId,
                    Title = lesson.Title,
                    OrderNumber = lesson.OrderNumber
                }).ToList()
            });
        }

        [HttpGet]
        public async Task<IActionResult> Create(CancellationToken cancellationToken)
        {
            var model = new AdminCourseViewModel();
            await PopulateCategoriesAsync(model, cancellationToken);
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminCourseViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                await PopulateCategoriesAsync(model, cancellationToken);
                return View(model);
            }

            var result = await _courseService.CreateAsync(ActorContext, ToDto(model), cancellationToken);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "تعذر إنشاء الكورس.");
                await PopulateCategoriesAsync(model, cancellationToken);
                return View(model);
            }

            TempData["SuccessMessage"] = "تم إنشاء الكورس كمسودة.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var course = await _courseService.GetForEditAsync(ActorContext, id, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            var model = ToViewModel(course);
            await PopulateCategoriesAsync(model, cancellationToken);
            return View(model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdminCourseViewModel model, CancellationToken cancellationToken)
        {
            var course = await _courseService.GetForEditAsync(ActorContext, id, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                model.CourseId = id;
                await PopulateCategoriesAsync(model, cancellationToken);
                return View(model);
            }

            var result = await _courseService.UpdateAsync(ActorContext, id, ToDto(model), cancellationToken);
            if (!result.Succeeded)
            {
                if (result.Error == "الكورس غير موجود.")
                {
                    return NotFound();
                }

                ModelState.AddModelError(string.Empty, result.Error ?? "تعذر تحديث الكورس.");
                model.CourseId = id;
                await PopulateCategoriesAsync(model, cancellationToken);
                return View(model);
            }

            TempData["SuccessMessage"] = "تم تحديث الكورس بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var course = await _courseService.GetForEditAsync(ActorContext, id, cancellationToken);
            return course is null ? NotFound() : View(ToViewModel(course));
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
        {
            var course = await _courseService.GetForEditAsync(ActorContext, id, cancellationToken);
            if (course is null)
            {
                return NotFound();
            }

            var model = ToViewModel(course);
            if (!ModelState.IsValid)
            {
                return View("Delete", model);
            }

            var result = await _courseService.DeleteAsync(id, cancellationToken);
            if (!result.Succeeded)
            {
                if (result.Error == "الكورس غير موجود.")
                {
                    return NotFound();
                }

                ModelState.AddModelError(string.Empty, result.Error ?? "تعذر حذف الكورس.");
                return View("Delete", model);
            }

            TempData["SuccessMessage"] = "تم حذف الكورس بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Publish(int id, CancellationToken cancellationToken)
        {
            return await SetPublishedAsync(id, true, cancellationToken);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Unpublish(int id, CancellationToken cancellationToken)
        {
            return await SetPublishedAsync(id, false, cancellationToken);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveCourse(int id, CancellationToken cancellationToken)
        {
            var result = await _courseService.ApproveCourseAsync(id, cancellationToken);
            SetModerationMessage(result, "تم اعتماد الكورس.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UnapproveCourse(int id, CancellationToken cancellationToken)
        {
            var result = await _courseService.UnapproveCourseAsync(id, cancellationToken);
            SetModerationMessage(result, "تم إلغاء اعتماد الكورس.");
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectCourse(int id, string reason, CancellationToken cancellationToken)
        {
            var result = await _courseService.RejectCourseAsync(id, reason, cancellationToken);
            SetModerationMessage(result, "تم رفض الكورس.");
            return RedirectToAction(nameof(Index));
        }

        private async Task<IActionResult> SetPublishedAsync(int id, bool isPublished, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _courseService.SetPublishedAsync(ActorContext, id, isPublished, cancellationToken);
            if (!result.Succeeded)
            {
                if (result.Error == "الكورس غير موجود.")
                {
                    return NotFound();
                }

                TempData["ErrorMessage"] = result.Error ?? "تعذر تحديث حالة النشر.";
                return RedirectToAction(nameof(Index));
            }

            TempData["SuccessMessage"] = isPublished ? "تم نشر الكورس." : "تم إلغاء نشر الكورس.";
            return RedirectToAction(nameof(Index));
        }

        private async Task PopulateCategoriesAsync(AdminCourseViewModel model, CancellationToken cancellationToken)
        {
            var categories = await _categoryService.GetAllAsync(cancellationToken);
            model.Categories = categories.Select(category => new SelectListItem
            {
                Value = category.CategoryId.ToString(),
                Text = category.CategoryName
            }).ToList();
        }

        private void SetModerationMessage(Web.BLL.DTOs.OperationResult result, string successMessage)
        {
            TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
                result.Succeeded ? successMessage : result.Error ?? "تعذر تحديث حالة الاعتماد.";
        }

        private static AdminCourseViewModel ToViewModel(CourseDto dto)
        {
            return new AdminCourseViewModel
            {
                CourseId = dto.CourseId,
                Title = dto.Title,
                Description = dto.Description,
                ImageURL = dto.ImageURL,
                CategoryId = dto.CategoryId,
                CategoryName = dto.CategoryName,
                LessonCount = dto.LessonCount,
                Price = dto.Price,
                DiscountPrice = dto.DiscountPrice,
                IsPublished = dto.IsPublished,
                ApprovalStatus = dto.ApprovalStatus,
                RejectionReason = dto.RejectionReason
            };
        }

        private static CourseDto ToDto(AdminCourseViewModel model)
        {
            return new CourseDto
            {
                CourseId = model.CourseId,
                Title = model.Title,
                Description = model.Description,
                ImageURL = model.ImageURL,
                CategoryId = model.CategoryId,
                Price = model.Price,
                DiscountPrice = model.DiscountPrice
            };
        }
    }
}