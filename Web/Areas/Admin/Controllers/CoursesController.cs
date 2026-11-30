using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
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
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var courses = await _courseService.GetAllForAdminAsync(cancellationToken);
            return View(courses.Select(ToViewModel).ToList());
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

            var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(instructorId))
            {
                ModelState.AddModelError(string.Empty, "تعذر تحديد حساب المدير الحالي.");
                await PopulateCategoriesAsync(model, cancellationToken);
                return View(model);
            }

            var result = await _courseService.CreateAsync(ToDto(model), instructorId, cancellationToken);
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
            var course = await _courseService.GetForEditAsync(id, cancellationToken);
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
            var course = await _courseService.GetForEditAsync(id, cancellationToken);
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

            var result = await _courseService.UpdateAsync(id, ToDto(model), cancellationToken);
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
            var course = await _courseService.GetForEditAsync(id, cancellationToken);
            return course is null ? NotFound() : View(ToViewModel(course));
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
        {
            var course = await _courseService.GetForEditAsync(id, cancellationToken);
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

        private async Task<IActionResult> SetPublishedAsync(int id, bool isPublished, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _courseService.SetPublishedAsync(id, isPublished, cancellationToken);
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

        private static AdminCourseViewModel ToViewModel(CourseDto dto)
        {
            return new AdminCourseViewModel
            {
                CourseId = dto.CourseId,
                Title = dto.Title,
                Descripation = dto.Descripation,
                ImageURL = dto.ImageURL,
                CategoryId = dto.CategoryId,
                CategoryName = dto.CategoryName,
                LessonCount = dto.LessonCount,
                IsPublished = dto.IsPublished
            };
        }

        private static CourseDto ToDto(AdminCourseViewModel model)
        {
            return new CourseDto
            {
                CourseId = model.CourseId,
                Title = model.Title,
                Descripation = model.Descripation,
                ImageURL = model.ImageURL,
                CategoryId = model.CategoryId
            };
        }
    }
}