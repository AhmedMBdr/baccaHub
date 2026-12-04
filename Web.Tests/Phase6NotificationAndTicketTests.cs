using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL.ServicesImplement;
using Web.DAL.Entites;
using Web.DAL.Enums;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class Phase6NotificationAndTicketTests
{
    [Fact]
    public async Task Notifications_are_created_listed_and_marked_read()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var user = Seed.Student(db);
        var service = new NotificationService(db, NullLogger<NotificationService>.Instance);

        await service.CreateAsync(user.Id, "عنوان", "رسالة", "/Dashboard");
        await service.CreateAsync(user.Id, "عنوان ثانٍ", "رسالة ثانية", "/Contact");

        Assert.Equal(2, await service.GetUnreadCountAsync(user.Id));
        var notifications = await service.GetForUserAsync(user.Id);
        Assert.Equal(2, notifications.Count);

        Assert.True((await service.MarkReadAsync(user.Id, notifications[0].NotificationId)).Succeeded);
        Assert.Equal(1, await service.GetUnreadCountAsync(user.Id));

        Assert.True((await service.MarkAllReadAsync(user.Id)).Succeeded);
        Assert.Equal(0, await service.GetUnreadCountAsync(user.Id));
    }

    [Fact]
    public async Task Support_tickets_can_be_created_replied_and_resolved()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var user = Seed.Student(db);
        var notifications = new NotificationService(db, NullLogger<NotificationService>.Instance);
        var service = new SupportTicketService(db, notifications);

        var created = await service.CreateAsync(user.Id, "مشكلة في الدفع", "مشكلة في الدفع", "لم يتم تفعيل الكورس.");
        Assert.True(created.Succeeded);

        var ticket = Assert.Single(await service.GetForUserAsync(user.Id));
        Assert.Equal(TicketStatus.Open, ticket.Status);

        var replied = await service.ReplyAsync(ticket.SupportTicketId, "تم تفعيل الكورس.", true);
        Assert.True(replied.Succeeded);

        var updated = Assert.Single(await service.GetForUserAsync(user.Id));
        Assert.Equal(TicketStatus.Resolved, updated.Status);
        Assert.Equal("تم تفعيل الكورس.", updated.AdminReply);
        Assert.NotNull(updated.ResolvedAt);
        Assert.Equal(1, await notifications.GetUnreadCountAsync(user.Id));
    }

    [Fact]
    public async Task Course_and_lesson_approval_notify_the_instructor()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var instructor = Seed.Student(db);
        var course = Seed.Course(db);
        course.InstructorId = instructor.Id;
        course.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        await db.SaveChangesAsync();
        var notifications = new NotificationService(db, NullLogger<NotificationService>.Instance);
        var courses = new CourseService(db, NullLogger<CourseService>.Instance, notifications);

        Assert.True((await courses.ApproveCourseAsync(course.CourseId)).Succeeded);
        Assert.Single(await notifications.GetForUserAsync(instructor.Id));

        var lesson = Seed.Lesson(db, course);
        lesson.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        await db.SaveChangesAsync();
        var lessons = new LessonService(db, NullLogger<LessonService>.Instance, notifications);

        Assert.True((await lessons.ApproveLessonAsync(lesson.LessonId)).Succeeded);
        Assert.Equal(2, (await notifications.GetForUserAsync(instructor.Id)).Count);
    }

    [Fact]
    public async Task Payout_transfer_notifies_the_instructor()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var instructor = Seed.Student(db);
        var request = new PayoutRequest
        {
            InstructorId = instructor.Id,
            Amount = 150m,
            PayoutMethod = "InstaPay",
            AccountDetails = "instructor@example.test",
            Status = PayoutStatus.Pending,
            RequestedAt = DateTime.UtcNow
        };
        db.PayoutRequests.Add(request);
        await db.SaveChangesAsync();
        var notifications = new NotificationService(db, NullLogger<NotificationService>.Instance);
        var service = new PayoutService(db, NullLogger<PayoutService>.Instance, notifications);

        Assert.True((await service.MarkTransferredAsync(request.PayoutRequestId, "TRX-1", null)).Succeeded);
        var notification = Assert.Single(await notifications.GetForUserAsync(instructor.Id));
        Assert.Contains("تحويل", notification.Title);
    }

    [Fact]
    public async Task Community_reply_notifies_the_post_author()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        var instructor = Seed.Student(db);
        course.InstructorId = instructor.Id;
        await db.SaveChangesAsync();
        var author = Seed.Student(db);
        Seed.Enroll(db, author, course);
        var notifications = new NotificationService(db, NullLogger<NotificationService>.Instance);
        var service = new CommunityService(db, notifications);

        Assert.True((await service.CreatePostAsync(author.Id, false, course.CourseId, null, "سؤال", "كيف أبدأ؟")).Succeeded);
        var post = await db.DiscussionPosts.SingleAsync();
        Assert.True((await service.AddReplyAsync(instructor.Id, false, post.DiscussionPostId, "ابدأ بالدرس الأول.")).Succeeded);

        var notification = Assert.Single(await notifications.GetForUserAsync(author.Id));
        Assert.Contains("رد", notification.Title);
    }

    [Fact]
    public async Task InstaPay_decision_notifies_the_student()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var instructor = Seed.Student(db);
        var student = Seed.Student(db);
        var course = Seed.Course(db);
        course.Price = 100m;
        course.InstructorId = instructor.Id;
        await db.SaveChangesAsync();
        var notifications = new NotificationService(db, NullLogger<NotificationService>.Instance);
        var service = new PaymentService(
            db,
            new EnrollmentService(db, NullLogger<EnrollmentService>.Instance),
            NullLogger<PaymentService>.Instance,
            notifications);

        Assert.True((await service.SubmitInstaPayPaymentAsync(
            student.Id, course.CourseId, null, "REF-1", "App_Data/PaymentProofs/test.png")).Succeeded);
        var payment = await db.Payments.SingleAsync();

        Assert.True((await service.ReviewInstaPayAsync("admin-id", payment.PaymentId, false, "إيصال غير واضح")).Succeeded);
        var notification = Assert.Single(await notifications.GetForUserAsync(student.Id));
        Assert.Contains("رفض", notification.Title);
    }
}
