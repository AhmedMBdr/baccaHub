namespace Web.BLL.DTOs;

public enum CommunityAccessStatus
{
    Ok,
    NotFound,
    Forbidden
}

public sealed record CommunityBoardResult(CommunityAccessStatus Status, CommunityBoardDto? Board);

public sealed record CommunityPostResult(CommunityAccessStatus Status, CommunityPostDetailsDto? Post);

public sealed record CommunityActionResult(CommunityAccessStatus Status, string? Error)
{
    public bool Succeeded => Status == CommunityAccessStatus.Ok && Error is null;

    public static CommunityActionResult Ok() => new(CommunityAccessStatus.Ok, null);
    public static CommunityActionResult Invalid(string error) => new(CommunityAccessStatus.Ok, error);
    public static CommunityActionResult NotFound() => new(CommunityAccessStatus.NotFound, null);
    public static CommunityActionResult Forbidden() => new(CommunityAccessStatus.Forbidden, null);
}

public sealed class CommunityLessonDto
{
    public int LessonId { get; set; }
    public string Title { get; set; } = string.Empty;
}

public sealed class CommunityBoardDto
{
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public bool CanModerate { get; set; }
    public IReadOnlyList<CommunityLessonDto> Lessons { get; set; } = Array.Empty<CommunityLessonDto>();
    public IReadOnlyList<CommunityPostDto> Posts { get; set; } = Array.Empty<CommunityPostDto>();
}

public sealed class CommunityPostDto
{
    public int PostId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public bool IsInstructorAuthor { get; set; }
    public bool IsPinned { get; set; }
    public bool IsResolved { get; set; }
    public int ReplyCount { get; set; }
    public string? LessonTitle { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class CommunityPostDetailsDto
{
    public int PostId { get; set; }
    public int CourseId { get; set; }
    public string CourseTitle { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public bool IsInstructorAuthor { get; set; }
    public bool IsPinned { get; set; }
    public bool IsResolved { get; set; }
    public string? LessonTitle { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool CanModerate { get; set; }
    public bool CanAcceptAnswer { get; set; }
    public IReadOnlyList<CommunityReplyDto> Replies { get; set; } = Array.Empty<CommunityReplyDto>();
}

public sealed class CommunityReplyDto
{
    public int ReplyId { get; set; }
    public string Body { get; set; } = string.Empty;
    public string AuthorName { get; set; } = string.Empty;
    public bool IsInstructorAuthor { get; set; }
    public bool IsAcceptedAnswer { get; set; }
    public DateTime CreatedAt { get; set; }
}
