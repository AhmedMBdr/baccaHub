using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.ViewModel;

namespace Web.Controllers
{
    public class HomeController : Controller
    {
        private readonly ICategoryService _categoryService;
        private readonly ICourseService _courseService;

        public HomeController(ICategoryService categoryService, ICourseService courseService)
        {
            _categoryService = categoryService;
            _courseService = courseService;
        }

        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var categoryDtos = await _categoryService.GetAllAsync(cancellationToken);
            var courseDtos = await _courseService.GetCatalogAsync(cancellationToken);
            var iconClasses = new[] { "purple", "blue", "orange", "green" };
            var coverClasses = new[] { "cover-purple", "cover-blue", "cover-orange", "cover-green", "cover-dark", "cover-pink" };

            var model = new HomeIndexViewModel
            {
                Categories = categoryDtos.Select(category => new CategoryViewModel
                {
                    CategoryId = category.CategoryId,
                    CategoryName = category.CategoryName,
                    Descripation = category.Descripation,
                    IconClass = iconClasses[category.CategoryId % iconClasses.Length]
                }).ToList(),
                Courses = courseDtos.Select(course => new CourseCardViewModel
                {
                    CourseId = course.CourseId,
                    Title = course.Title,
                    Descripation = course.Descripation,
                    ImageURL = course.ImageURL,
                    CategoryId = course.CategoryId,
                    CategoryName = course.CategoryName,
                    LessonCount = course.LessonCount,
                    AverageRating = course.AverageRating,
                    ReviewCount = course.ReviewCount,
                    Price = course.Price,
                    DiscountPrice = course.DiscountPrice,
                    CoverClass = coverClasses[Math.Abs(course.CourseId % coverClasses.Length)]
                }).ToList(),
                CourseCount = courseDtos.Count
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
