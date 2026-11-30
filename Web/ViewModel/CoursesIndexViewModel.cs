namespace Web.ViewModel
{
    public class CoursesIndexViewModel
    {
        public IReadOnlyList<CategoryViewModel> Categories { get; set; } = Array.Empty<CategoryViewModel>();
        public IReadOnlyList<CourseCardViewModel> Courses { get; set; } = Array.Empty<CourseCardViewModel>();
        public int? SelectedCategoryId { get; set; }
        public bool HasVisibleCourses { get; set; }
    }
}
