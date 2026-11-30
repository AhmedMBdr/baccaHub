using Microsoft.AspNetCore.Mvc;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel.Admin;

namespace Web.Areas.Admin.Controllers
{
    public class CategoriesController : AdminControllerBase
    {
        private readonly ICategoryService _categoryService;

        public CategoriesController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var categories = await _categoryService.GetAllAsync(cancellationToken);
            return View(categories.Select(ToViewModel).ToList());
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new AdminCategoryViewModel());
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminCategoryViewModel model, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var result = await _categoryService.CreateAsync(ToDto(model), cancellationToken);
            if (!result.Succeeded)
            {
                ModelState.AddModelError(string.Empty, result.Error ?? "تعذر إنشاء التصنيف.");
                return View(model);
            }

            TempData["SuccessMessage"] = "تم إنشاء التصنيف بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
        {
            var category = await _categoryService.GetForEditAsync(id, cancellationToken);
            return category is null ? NotFound() : View(ToViewModel(category));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdminCategoryViewModel model, CancellationToken cancellationToken)
        {
            var category = await _categoryService.GetForEditAsync(id, cancellationToken);
            if (category is null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                model.CategoryId = id;
                return View(model);
            }

            var result = await _categoryService.UpdateAsync(id, ToDto(model), cancellationToken);
            if (!result.Succeeded)
            {
                if (result.Error == "التصنيف غير موجود.")
                {
                    return NotFound();
                }

                ModelState.AddModelError(string.Empty, result.Error ?? "تعذر تحديث التصنيف.");
                model.CategoryId = id;
                return View(model);
            }

            TempData["SuccessMessage"] = "تم تحديث التصنيف بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        {
            var category = await _categoryService.GetForEditAsync(id, cancellationToken);
            return category is null ? NotFound() : View(ToViewModel(category));
        }

        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, CancellationToken cancellationToken)
        {
            var category = await _categoryService.GetForEditAsync(id, cancellationToken);
            if (category is null)
            {
                return NotFound();
            }

            var model = ToViewModel(category);
            if (!ModelState.IsValid)
            {
                return View("Delete", model);
            }

            var result = await _categoryService.DeleteAsync(id, cancellationToken);
            if (!result.Succeeded)
            {
                if (result.Error == "التصنيف غير موجود.")
                {
                    return NotFound();
                }

                ModelState.AddModelError(string.Empty, result.Error ?? "تعذر حذف التصنيف.");
                return View("Delete", model);
            }

            TempData["SuccessMessage"] = "تم حذف التصنيف بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        private static AdminCategoryViewModel ToViewModel(CategoryDto dto)
        {
            return new AdminCategoryViewModel
            {
                CategoryId = dto.CategoryId,
                CategoryName = dto.CategoryName,
                Descripation = dto.Descripation ?? string.Empty
            };
        }

        private static CategoryDto ToDto(AdminCategoryViewModel model)
        {
            return new CategoryDto
            {
                CategoryId = model.CategoryId,
                CategoryName = model.CategoryName,
                Descripation = model.Descripation
            };
        }
    }
}