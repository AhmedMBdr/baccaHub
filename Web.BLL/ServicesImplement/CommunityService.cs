using Microsoft.EntityFrameworkCore;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entites;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement;

public sealed class CommunityService : ICommunityService
{
    private sealed record CourseAccessInfo(int CourseId, string Title, string? InstructorId, bool IsPublished);

    private readonly EcommerceDbContext _context;
    private readonly INotificationService? _notificationService;

    public CommunityService(
        EcommerceDbContext context,
        INotificationService? notificationService = null)
    {
        _context = context;
        _notificationService = notificationService;
    }

    public async Task<CommunityBoardResult> GetBoardAsync(string userId, bool isAdmin, int courseId, CancellationToken cancellationToken = default)
    {
        var course = await LoadCourseAsync(courseId, cancellationToken);
        if (course is null)
        {
            return new CommunityBoardResult(CommunityAccessStatus.NotFound, null);
        }

        if (!await CanAccessAsync(userId, isAdmin, course, cancellationToken))
        {
            return new CommunityBoardResult(CommunityAccessStatus.Forbidden, null);
        }

        var lessons = await _context.Lessons.AsNoTracking()
            .Where(lesson => lesson.CourseId == courseId && lesson.ApprovalStatus == ContentApprovalStatus.Approved)
            .OrderBy(lesson => lesson.OrderNumber)
            .ThenBy(lesson => lesson.LessonId)
            .Select(lesson => new CommunityLessonDto { LessonId = lesson.LessonId, Title = lesson.Title })
            .ToListAsync(cancellationToken);

        var instructorId = course.InstructorId;
        var posts = await _context.DiscussionPosts.AsNoTracking()
            .Where(post => post.CourseId == courseId)
            .OrderByDescending(post => post.IsPinned)
            .ThenByDescending(post => post.CreatedAt)
            .ThenByDescending(post => post.DiscussionPostId)
            .Select(post => new CommunityPostDto
            {
                PostId = post.DiscussionPostId,
                Title = post.Title,
                Body = post.Body,
                AuthorName = _context.Users.Where(user => user.Id == post.AuthorId)
                    .Select(user => user.FullName).FirstOrDefault() ?? "طالب",
                IsInstructorAuthor = instructorId != null && post.AuthorId == instructorId,
                IsPinned = post.IsPinned,
                IsResolved = post.IsResolved,
                ReplyCount = _context.DiscussionReplies.Count(reply => reply.DiscussionPostId == post.DiscussionPostId),
                LessonTitle = post.LessonId == null
                    ? null
                    : _context.Lessons.Where(lesson => lesson.LessonId == post.LessonId)
                        .Select(lesson => lesson.Title).FirstOrDefault(),
                CreatedAt = post.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return new CommunityBoardResult(CommunityAccessStatus.Ok, new CommunityBoardDto
        {
            CourseId = course.CourseId,
            CourseTitle = course.Title,
            CanModerate = IsModerator(userId, isAdmin, course),
            Lessons = lessons,
            Posts = posts
        });
    }

    public async Task<CommunityPostResult> GetPostAsync(string userId, bool isAdmin, int postId, CancellationToken cancellationToken = default)
    {
        var post = await _context.DiscussionPosts.AsNoTracking()
            .Where(item => item.DiscussionPostId == postId)
            .Select(item => new
            {
                item.DiscussionPostId,
                item.CourseId,
                item.Title,
                item.Body,
                item.AuthorId,
                item.IsPinned,
                item.IsResolved,
                item.LessonId,
                item.CreatedAt,
                CourseTitle = _context.Courses.Where(course => course.CourseId == item.CourseId)
                    .Select(course => course.Title).FirstOrDefault() ?? string.Empty,
                InstructorId = _context.Courses.Where(course => course.CourseId == item.CourseId)
                    .Select(course => course.InstructorId).FirstOrDefault(),
                IsPublished = _context.Courses.Where(course => course.CourseId == item.CourseId)
                    .Select(course => course.IsPublished).FirstOrDefault(),
                AuthorName = _context.Users.Where(user => user.Id == item.AuthorId)
                    .Select(user => user.FullName).FirstOrDefault() ?? "طالب",
                LessonTitle = item.LessonId == null
                    ? null
                    : _context.Lessons.Where(lesson => lesson.LessonId == item.LessonId)
                        .Select(lesson => lesson.Title).FirstOrDefault()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (post is null)
        {
            return new CommunityPostResult(CommunityAccessStatus.NotFound, null);
        }

        var course = new CourseAccessInfo(post.CourseId, post.CourseTitle, post.InstructorId, post.IsPublished);
        if (!await CanAccessAsync(userId, isAdmin, course, cancellationToken))
        {
            return new CommunityPostResult(CommunityAccessStatus.Forbidden, null);
        }

        var instructorId = course.InstructorId;
        var replies = await _context.DiscussionReplies.AsNoTracking()
            .Where(reply => reply.DiscussionPostId == postId)
            .OrderBy(reply => reply.CreatedAt)
            .ThenBy(reply => reply.DiscussionReplyId)
            .Select(reply => new CommunityReplyDto
            {
                ReplyId = reply.DiscussionReplyId,
                Body = reply.Body,
                AuthorName = _context.Users.Where(user => user.Id == reply.AuthorId)
                    .Select(user => user.FullName).FirstOrDefault() ?? "طالب",
                IsInstructorAuthor = instructorId != null && reply.AuthorId == instructorId,
                IsAcceptedAnswer = reply.IsAcceptedAnswer,
                CreatedAt = reply.CreatedAt
            })
            .ToListAsync(cancellationToken);

        var canModerate = IsModerator(userId, isAdmin, course);
        return new CommunityPostResult(CommunityAccessStatus.Ok, new CommunityPostDetailsDto
        {
            PostId = post.DiscussionPostId,
            CourseId = post.CourseId,
            CourseTitle = post.CourseTitle,
            Title = post.Title,
            Body = post.Body,
            AuthorName = post.AuthorName,
            IsInstructorAuthor = instructorId != null && post.AuthorId == instructorId,
            IsPinned = post.IsPinned,
            IsResolved = post.IsResolved,
            LessonTitle = post.LessonTitle,
            CreatedAt = post.CreatedAt,
            CanModerate = canModerate,
            CanAcceptAnswer = canModerate || post.AuthorId == userId,
            Replies = replies
        });
    }

    public async Task<CommunityActionResult> CreatePostAsync(string userId, bool isAdmin, int courseId, int? lessonId, string? title, string? body, CancellationToken cancellationToken = default)
    {
        var course = await LoadCourseAsync(courseId, cancellationToken);
        if (course is null)
        {
            return CommunityActionResult.NotFound();
        }

        if (!await CanAccessAsync(userId, isAdmin, course, cancellationToken))
        {
            return CommunityActionResult.Forbidden();
        }

        if (string.IsNullOrWhiteSpace(title) || title.Trim().Length > 200 ||
            string.IsNullOrWhiteSpace(body) || body.Trim().Length > 4000)
        {
            return CommunityActionResult.Invalid("العنوان مطلوب حتى 200 حرف، والمحتوى مطلوب حتى 4000 حرف.");
        }

        if (lessonId.HasValue && !await _context.Lessons.AsNoTracking().AnyAsync(
                lesson => lesson.LessonId == lessonId.Value && lesson.CourseId == courseId,
                cancellationToken))
        {
            return CommunityActionResult.Invalid("الدرس المحدد لا ينتمي لهذا الكورس.");
        }

        _context.DiscussionPosts.Add(new DiscussionPost
        {
            CourseId = courseId,
            LessonId = lessonId,
            AuthorId = userId,
            Title = title.Trim(),
            Body = body.Trim(),
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync(cancellationToken);
        return CommunityActionResult.Ok();
    }

    public async Task<CommunityActionResult> AddReplyAsync(string userId, bool isAdmin, int postId, string? body, CancellationToken cancellationToken = default)
    {
        var post = await _context.DiscussionPosts.AsNoTracking()
            .Where(item => item.DiscussionPostId == postId)
            .Select(item => new { item.CourseId, item.AuthorId, item.Title })
            .FirstOrDefaultAsync(cancellationToken);
        if (post is null)
        {
            return CommunityActionResult.NotFound();
        }

        var course = await LoadCourseAsync(post.CourseId, cancellationToken);
        if (course is null)
        {
            return CommunityActionResult.NotFound();
        }

        if (!await CanAccessAsync(userId, isAdmin, course, cancellationToken))
        {
            return CommunityActionResult.Forbidden();
        }

        if (string.IsNullOrWhiteSpace(body) || body.Trim().Length > 3000)
        {
            return CommunityActionResult.Invalid("محتوى الرد مطلوب حتى 3000 حرف.");
        }

        _context.DiscussionReplies.Add(new DiscussionReply
        {
            DiscussionPostId = postId,
            AuthorId = userId,
            Body = body.Trim(),
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync(cancellationToken);

        if (_notificationService is not null && post.AuthorId != userId)
        {
            await _notificationService.CreateAsync(
                post.AuthorId,
                "رد جديد على موضوعك",
                $"تم إضافة رد جديد على موضوع «{post.Title}».",
                $"/Community/PostDetails/{postId}",
                cancellationToken);
        }

        return CommunityActionResult.Ok();
    }

    public async Task<CommunityActionResult> TogglePinAsync(string userId, bool isAdmin, int postId, CancellationToken cancellationToken = default)
    {
        var post = await _context.DiscussionPosts.FirstOrDefaultAsync(
            item => item.DiscussionPostId == postId, cancellationToken);
        if (post is null)
        {
            return CommunityActionResult.NotFound();
        }

        var course = await LoadCourseAsync(post.CourseId, cancellationToken);
        if (course is null)
        {
            return CommunityActionResult.NotFound();
        }

        if (!await CanAccessAsync(userId, isAdmin, course, cancellationToken) ||
            !IsModerator(userId, isAdmin, course))
        {
            return CommunityActionResult.Forbidden();
        }

        post.IsPinned = !post.IsPinned;
        await _context.SaveChangesAsync(cancellationToken);
        return CommunityActionResult.Ok();
    }

    public async Task<CommunityActionResult> AcceptAnswerAsync(string userId, bool isAdmin, int replyId, CancellationToken cancellationToken = default)
    {
        var reply = await _context.DiscussionReplies.AsNoTracking()
            .Where(item => item.DiscussionReplyId == replyId)
            .Select(item => new { item.DiscussionPostId })
            .FirstOrDefaultAsync(cancellationToken);
        if (reply is null)
        {
            return CommunityActionResult.NotFound();
        }

        var post = await _context.DiscussionPosts.AsNoTracking()
            .Where(item => item.DiscussionPostId == reply.DiscussionPostId)
            .Select(item => new { item.DiscussionPostId, item.CourseId, item.AuthorId })
            .FirstOrDefaultAsync(cancellationToken);
        if (post is null)
        {
            return CommunityActionResult.NotFound();
        }

        var course = await LoadCourseAsync(post.CourseId, cancellationToken);
        if (course is null)
        {
            return CommunityActionResult.NotFound();
        }

        if (!await CanAccessAsync(userId, isAdmin, course, cancellationToken))
        {
            return CommunityActionResult.Forbidden();
        }

        if (!IsModerator(userId, isAdmin, course) && post.AuthorId != userId)
        {
            return CommunityActionResult.Forbidden();
        }

        var replies = await _context.DiscussionReplies
            .Where(item => item.DiscussionPostId == post.DiscussionPostId)
            .ToListAsync(cancellationToken);
        foreach (var item in replies)
        {
            item.IsAcceptedAnswer = item.DiscussionReplyId == replyId;
        }

        var trackedPost = await _context.DiscussionPosts.FirstAsync(
            item => item.DiscussionPostId == post.DiscussionPostId, cancellationToken);
        trackedPost.IsResolved = true;

        await _context.SaveChangesAsync(cancellationToken);
        return CommunityActionResult.Ok();
    }

    private Task<CourseAccessInfo?> LoadCourseAsync(int courseId, CancellationToken cancellationToken) =>
        _context.Courses.AsNoTracking()
            .Where(course => course.CourseId == courseId)
            .Select(course => new CourseAccessInfo(
                course.CourseId, course.Title, course.InstructorId, course.IsPublished))
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<bool> CanAccessAsync(string userId, bool isAdmin, CourseAccessInfo course, CancellationToken cancellationToken)
    {
        if (isAdmin)
        {
            return true;
        }

        if (string.IsNullOrWhiteSpace(userId))
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(course.InstructorId) && course.InstructorId == userId)
        {
            return true;
        }

        if (!course.IsPublished)
        {
            return false;
        }

        return await _context.Enrollments.AsNoTracking().AnyAsync(enrollment =>
            enrollment.UserId == userId &&
            enrollment.CourseId == course.CourseId &&
            enrollment.statues == EnrollmentStatuses.Active,
            cancellationToken);
    }

    private static bool IsModerator(string userId, bool isAdmin, CourseAccessInfo course) =>
        isAdmin || (!string.IsNullOrWhiteSpace(course.InstructorId) && course.InstructorId == userId);
}
