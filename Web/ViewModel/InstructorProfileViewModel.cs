using System.ComponentModel.DataAnnotations;

namespace Web.ViewModel;

public sealed class InstructorProfileViewModel
{
    public string InstructorId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? Headline { get; set; }
    public string? PortfolioUrl { get; set; }
    public decimal? AverageCourseRating { get; set; }
    public int CourseReviewCount { get; set; }
    public IReadOnlyList<InstructorPublicCourseViewModel> Courses { get; set; } = Array.Empty<InstructorPublicCourseViewModel>();
    public IReadOnlyList<InstructorPublicReviewViewModel> InstructorReviews { get; set; } = Array.Empty<InstructorPublicReviewViewModel>();
    public int ReviewPage { get; set; } = 1;
    public int ReviewTotalPages { get; set; } = 1;
    public bool ReviewHasPrevious => ReviewPage > 1;
    public bool ReviewHasNext => ReviewPage < ReviewTotalPages;
    public InstructorReviewFormViewModel? ReviewForm { get; set; }
}

public sealed class InstructorPublicCourseViewModel
{
    public int CourseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal? AverageRating { get; set; }
    public int ReviewCount { get; set; }
}

public sealed class InstructorPublicReviewViewModel
{
    public string ReviewerDisplayName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public sealed class InstructorReviewFormViewModel
{
    [Range(1, 5, ErrorMessage = "اختر تقييمًا من 1 إلى 5.")]
    public int Rating { get; set; }

    [Required(ErrorMessage = "اكتب تعليقًا عن المدرب.")]
    [StringLength(1000, ErrorMessage = "يجب ألا يزيد التعليق على 1000 حرف.")]
    public string Comment { get; set; } = string.Empty;
}

public sealed class StudentProfileViewModel
{
    public string FullName { get; set; } = string.Empty;
    public string? Bio { get; set; }
    public string? Email { get; set; }
    public DateTime CreatedAt { get; set; }
}
