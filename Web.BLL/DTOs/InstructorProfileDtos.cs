namespace Web.BLL.DTOs;

public sealed record InstructorProfileDto(
    string InstructorId,
    string FullName,
    string? Bio,
    string? Headline,
    string? PortfolioUrl,
    decimal? AverageCourseRating,
    int CourseReviewCount,
    IReadOnlyList<InstructorPublicCourseDto> Courses,
    IReadOnlyList<InstructorPublicReviewDto> InstructorReviews,
    int ReviewPage,
    int ReviewTotalPages,
    bool ReviewHasPrevious,
    bool ReviewHasNext,
    InstructorReviewFormDto? ReviewForm);

public sealed record InstructorPublicCourseDto(
    int CourseId,
    string Title,
    decimal? AverageRating,
    int ReviewCount);

public sealed record InstructorPublicReviewDto(
    string ReviewerDisplayName,
    int Rating,
    string Comment,
    DateTime CreatedAt);

public sealed record InstructorReviewFormDto(
    int Rating,
    string Comment);

public sealed record SubmitReviewDto(
    int Rating,
    string Comment);

public sealed record InstructorSettingsDto(
    string? Headline,
    string? Bio,
    string? PortfolioUrl);

public sealed record UpdateInstructorSettingsDto(
    string? Headline,
    string? Bio,
    string? PortfolioUrl);