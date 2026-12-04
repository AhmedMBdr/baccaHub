using Microsoft.EntityFrameworkCore;
using Web.BLL.DTOs;
using Web.BLL.ServicesImplement;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class Phase5CommunityTests
{
    [Fact]
    public async Task Non_enrolled_students_are_forbidden_and_enrolled_members_can_discuss()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        var instructor = Seed.Student(db);
        course.InstructorId = instructor.Id;
        await db.SaveChangesAsync();

        var enrolled = Seed.Student(db);
        Seed.Enroll(db, enrolled, course);
        var outsider = Seed.Student(db);
        var service = new CommunityService(db);

        var denied = await service.GetBoardAsync(outsider.Id, false, course.CourseId);
        Assert.Equal(CommunityAccessStatus.Forbidden, denied.Status);

        var allowed = await service.GetBoardAsync(enrolled.Id, false, course.CourseId);
        Assert.Equal(CommunityAccessStatus.Ok, allowed.Status);
        Assert.Equal(course.Title, allowed.Board!.CourseTitle);

        var created = await service.CreatePostAsync(
            enrolled.Id, false, course.CourseId, null, "كيف أبدأ؟", "ما هو ترتيب الدروس المناسب؟");
        Assert.True(created.Succeeded);

        var post = await db.DiscussionPosts.SingleAsync();
        var reply = await service.AddReplyAsync(
            instructor.Id, false, post.DiscussionPostId, "ابدأ بالدرس الأول ثم حل الاختبار.");
        Assert.True(reply.Succeeded);

        var details = await service.GetPostAsync(enrolled.Id, false, post.DiscussionPostId);
        Assert.Equal(CommunityAccessStatus.Ok, details.Status);
        var replyDto = Assert.Single(details.Post!.Replies);
        Assert.True(replyDto.IsInstructorAuthor);
        Assert.Equal("Test Student", details.Post.AuthorName);
    }

    [Fact]
    public async Task Only_the_course_instructor_or_admin_can_pin_and_the_post_author_can_accept_an_answer()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        var instructor = Seed.Student(db);
        course.InstructorId = instructor.Id;
        await db.SaveChangesAsync();

        var author = Seed.Student(db);
        Seed.Enroll(db, author, course);
        var service = new CommunityService(db);

        await service.CreatePostAsync(author.Id, false, course.CourseId, null, "سؤال", "محتوى السؤال");
        var post = await db.DiscussionPosts.SingleAsync();
        await service.AddReplyAsync(instructor.Id, false, post.DiscussionPostId, "هذه إجابة المدرب.");
        var reply = await db.DiscussionReplies.SingleAsync();

        var studentPin = await service.TogglePinAsync(author.Id, false, post.DiscussionPostId);
        Assert.Equal(CommunityAccessStatus.Forbidden, studentPin.Status);
        Assert.False((await db.DiscussionPosts.SingleAsync()).IsPinned);

        var instructorPin = await service.TogglePinAsync(instructor.Id, false, post.DiscussionPostId);
        Assert.True(instructorPin.Succeeded);
        Assert.True((await db.DiscussionPosts.SingleAsync()).IsPinned);

        var accepted = await service.AcceptAnswerAsync(author.Id, false, reply.DiscussionReplyId);
        Assert.True(accepted.Succeeded);
        Assert.True((await db.DiscussionPosts.SingleAsync()).IsResolved);
        Assert.True((await db.DiscussionReplies.SingleAsync()).IsAcceptedAnswer);
    }
}
