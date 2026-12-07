namespace Web.ViewModel
{
    public class CoursesIndexViewModel
    {
        public IReadOnlyList<CategoryViewModel> Categories { get; set; } = Array.Empty<CategoryViewModel>();
        public IReadOnlyList<CourseCardViewModel> Courses { get; set; } = Array.Empty<CourseCardViewModel>();
        public int? SelectedCategoryId { get; set; }
        public string? SearchQuery { get; set; }
        public string PriceFilter { get; set; } = "all";
        public string SortOrder { get; set; } = "newest";
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }
        public bool HasPrevious { get; set; }
        public bool HasNext { get; set; }
        public bool HasVisibleCourses { get; set; }
    }
}
