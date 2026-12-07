using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.Helpers;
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

            var model = new HomeIndexViewModel
            {
                Categories = categoryDtos.Select(category => new CategoryViewModel
                {
                    CategoryId = category.CategoryId,
                    CategoryName = category.CategoryName,
                    Description = category.Description,
                    IconClass = CourseCardStyles.IconClass(category.CategoryId)
                }).ToList(),
                Courses = courseDtos.Select(course => new CourseCardViewModel
                {
                    CourseId = course.CourseId,
                    Title = course.Title,
                    Description = course.Description,
                    ImageURL = course.ImageURL,
                    CategoryId = course.CategoryId,
                    CategoryName = course.CategoryName,
                    LessonCount = course.LessonCount,
                    AverageRating = course.AverageRating,
                    ReviewCount = course.ReviewCount,
                    Price = course.Price,
                    DiscountPrice = course.DiscountPrice,
                    CoverClass = CourseCardStyles.CoverClass(course.CourseId)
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
        [IgnoreAntiforgeryToken]
        public IActionResult Error(int? statusCode = null)
        {
            var code = statusCode.HasValue && statusCode.Value is >= 400 and < 600
                ? statusCode.Value
                : Response.StatusCode is >= 400 and < 600 ? Response.StatusCode : 500;
            Response.StatusCode = code;

            var (title, message) = code switch
            {
                404 => ("الصفحة غير موجودة", "عذراً، الصفحة التي تبحث عنها غير موجودة أو تم نقلها."),
                403 => ("غير مصرح لك بالوصول إلى هذه الصفحة", "ليس لديك صلاحية للوصول إلى هذا المحتوى. إذا كنت تعتقد أن هذا خطأ، فتواصل معنا."),
                _ => ("حدث خطأ", "حدث خطأ أثناء معالجة طلبك. يرجى المحاولة مرة أخرى لاحقاً.")
            };

            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
                StatusCode = code,
                Title = title,
                Message = message
            });
        }
    }
}
