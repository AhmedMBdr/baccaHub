using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel.Shared;

namespace Web.Areas.Instructor.Controllers;

public sealed class CoursesController : InstructorControllerBase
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
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        return View(await _courseService.GetForInstructorAsync(instructorId, page, pageSize, cancellationToken));
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new CourseFormViewModel();
        await PopulateCategoriesAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CourseFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(model, cancellationToken);
            return View(model);
        }

        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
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
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var course = await _courseService.GetForEditAsync(ActorContext, id, cancellationToken);
        if (course is null) return NotFound();

        var model = ToViewModel(course);
        await PopulateCategoriesAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CourseFormViewModel model, CancellationToken cancellationToken)
    {
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        if (await _courseService.GetForEditAsync(ActorContext, id, cancellationToken) is null)
            return NotFound();

        model.CourseId = id;
        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(model, cancellationToken);
            return View(model);
        }

        var result = await _courseService.UpdateAsync(ActorContext, id, ToDto(model), cancellationToken);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "تعذر تحديث الكورس.");
            await PopulateCategoriesAsync(model, cancellationToken);
            return View(model);
        }

        TempData["SuccessMessage"] = "تم تحديث الكورس.";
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
        var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(instructorId)) return Challenge();
        var result = await _courseService.SetPublishedAsync(ActorContext, id, isPublished, cancellationToken);
        TempData[result.Succeeded ? "SuccessMessage" : "ErrorMessage"] =
            result.Succeeded ? "تم تحديث حالة النشر." : result.Error ?? "تعذر تحديث حالة النشر.";
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateCategoriesAsync(CourseFormViewModel model, CancellationToken cancellationToken)
    {
        var categories = await _categoryService.GetAllAsync(cancellationToken);
        model.Categories = categories.Select(category => new SelectListItem
        {
            Value = category.CategoryId.ToString(),
            Text = category.CategoryName
        }).ToList();
    }

    private static CourseFormViewModel ToViewModel(CourseDto dto) => new()
    {
        CourseId = dto.CourseId,
        Title = dto.Title,
        Description = dto.Description,
        ImageURL = dto.ImageURL,
        CategoryId = dto.CategoryId,
        Price = dto.Price,
        DiscountPrice = dto.DiscountPrice
    };

    private static CourseDto ToDto(CourseFormViewModel model) => new()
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
