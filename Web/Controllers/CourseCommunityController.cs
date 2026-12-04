using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.BLL;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;

namespace Web.Controllers;

[Authorize]
[Route("Community")]
public sealed class CourseCommunityController : Controller
{
    private readonly ICommunityService _communityService;

    public CourseCommunityController(ICommunityService communityService) => _communityService = communityService;

    private bool IsAdmin => User.IsInRole(AppRoles.Admin);

    [HttpGet("")]
    [HttpGet("{courseId:int}")]
    public async Task<IActionResult> Index(int courseId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var result = await _communityService.GetBoardAsync(userId, IsAdmin, courseId, cancellationToken);
        return result.Status switch
        {
            CommunityAccessStatus.NotFound => NotFound(),
            CommunityAccessStatus.Forbidden => Forbid(),
            _ => View(result.Board)
        };
    }

    [HttpPost("CreatePost")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePost(int courseId, int? lessonId, string? title, string? body, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var result = await _communityService.CreatePostAsync(
            userId, IsAdmin, courseId, lessonId, title, body, cancellationToken);
        return Handle(result, () => RedirectToAction(nameof(Index), new { courseId }), "تم نشر الموضوع.");
    }

    [HttpGet("PostDetails/{postId:int}")]
    public async Task<IActionResult> PostDetails(int postId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var result = await _communityService.GetPostAsync(userId, IsAdmin, postId, cancellationToken);
        return result.Status switch
        {
            CommunityAccessStatus.NotFound => NotFound(),
            CommunityAccessStatus.Forbidden => Forbid(),
            _ => View(result.Post)
        };
    }

    [HttpPost("AddReply")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddReply(int postId, string? body, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var result = await _communityService.AddReplyAsync(userId, IsAdmin, postId, body, cancellationToken);
        return Handle(result, () => RedirectToAction(nameof(PostDetails), new { postId }), "تم إضافة الرد.");
    }

    [HttpPost("TogglePin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TogglePin(int postId, int courseId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var result = await _communityService.TogglePinAsync(userId, IsAdmin, postId, cancellationToken);
        return Handle(result, () => RedirectToAction(nameof(Index), new { courseId }), "تم تحديث حالة التثبيت.");
    }

    [HttpPost("AcceptAnswer")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptAnswer(int replyId, int postId, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var result = await _communityService.AcceptAnswerAsync(userId, IsAdmin, replyId, cancellationToken);
        return Handle(result, () => RedirectToAction(nameof(PostDetails), new { postId }), "تم اعتماد الإجابة.");
    }

    private IActionResult Handle(CommunityActionResult result, Func<IActionResult> redirect, string successMessage)
    {
        if (result.Status == CommunityAccessStatus.NotFound) return NotFound();
        if (result.Status == CommunityAccessStatus.Forbidden) return Forbid();

        TempData["Message"] = result.Succeeded ? successMessage : result.Error;
        TempData["MessageType"] = result.Succeeded ? "success" : "error";
        return redirect();
    }
}
