using Web.BLL.DTOs;

namespace Web.ViewModel;

public sealed class AdminCoursesIndexViewModel
{
    public IReadOnlyList<Admin.AdminCourseViewModel> Courses { get; set; } = Array.Empty<Admin.AdminCourseViewModel>();
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public bool HasPrevious { get; set; }
    public bool HasNext { get; set; }
    public int TotalCount { get; set; }
}
