using Web.BLL.DTOs;

namespace Web.BLL.ServicesInterfaces;

public interface ICommunityService
{
    Task<CommunityBoardResult> GetBoardAsync(string userId, bool isAdmin, int courseId, CancellationToken cancellationToken = default);
    Task<CommunityPostResult> GetPostAsync(string userId, bool isAdmin, int postId, CancellationToken cancellationToken = default);
    Task<CommunityActionResult> CreatePostAsync(string userId, bool isAdmin, int courseId, int? lessonId, string? title, string? body, CancellationToken cancellationToken = default);
    Task<CommunityActionResult> AddReplyAsync(string userId, bool isAdmin, int postId, string? body, CancellationToken cancellationToken = default);
    Task<CommunityActionResult> TogglePinAsync(string userId, bool isAdmin, int postId, CancellationToken cancellationToken = default);
    Task<CommunityActionResult> AcceptAnswerAsync(string userId, bool isAdmin, int replyId, CancellationToken cancellationToken = default);
}
