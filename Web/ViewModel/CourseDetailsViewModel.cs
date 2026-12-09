using System.ComponentModel.DataAnnotations;

namespace Web.ViewModel
{
    public class CourseDetailsViewModel
    {
        public int CourseId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ImageURL { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public decimal? DiscountPrice { get; set; }
        public bool IsPaid => Price > 0m;
        public decimal EffectivePrice => IsPaid && DiscountPrice is > 0m && DiscountPrice < Price ? DiscountPrice.Value : Price;
        public string? InstructorId { get; set; }
        public string? InstructorName { get; set; }
        public decimal? InstructorAverageRating { get; set; }
        public int InstructorReviewCount { get; set; }
        public bool IsAdminPreview { get; set; }
        public IReadOnlyList<CourseDetailsLessonViewModel> Lessons { get; set; } = Array.Empty<CourseDetailsLessonViewModel>();
        public IReadOnlyList<CourseDetailsAnnouncementViewModel> Announcements { get; set; } = Array.Empty<CourseDetailsAnnouncementViewModel>();
        public bool IsEnrolled { get; set; }
        public int? ContinueLessonId { get; set; }
        public decimal? AverageRating { get; set; }
        public int ReviewCount { get; set; }
        public IReadOnlyList<CourseDetailsReviewViewModel> Reviews { get; set; } = Array.Empty<CourseDetailsReviewViewModel>();
        public int ReviewPage { get; set; }
        public int ReviewPageSize { get; set; }
        public int ReviewTotalPages { get; set; }
        public bool ReviewHasPrevious { get; set; }
        public bool ReviewHasNext { get; set; }
        public CourseReviewFormViewModel? ReviewForm { get; set; }
    }

    public class CourseDetailsLessonViewModel
    {
        public int LessonId { get; set; }
        public string Title { get; set; } = string.Empty;
        public int OrderNumber { get; set; }
        public bool IsCompleted { get; set; }
    }

    public class CourseDetailsAnnouncementViewModel
    {
        public string Title { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class CourseDetailsReviewViewModel
    {
        public string ReviewerFullName { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class CourseReviewFormViewModel
    {
        [Range(1, 5, ErrorMessage = "اختر تقييمًا من 1 إلى 5.")]
        public int Rating { get; set; }

        [StringLength(1000, ErrorMessage = "يجب ألا يزيد التعليق على 1000 حرف.")]
        public string? Comment { get; set; }
    }
}