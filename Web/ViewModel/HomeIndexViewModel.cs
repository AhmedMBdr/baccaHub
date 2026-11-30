namespace Web.ViewModel
{
    public class HomeIndexViewModel
    {
        public IReadOnlyList<CategoryViewModel> Categories { get; set; } = Array.Empty<CategoryViewModel>();
        public IReadOnlyList<CourseCardViewModel> Courses { get; set; } = Array.Empty<CourseCardViewModel>();
        public int CourseCount { get; set; }
    }
}
