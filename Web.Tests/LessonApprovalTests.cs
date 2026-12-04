using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL.DTOs;
using Web.BLL.ServicesImplement;
using Web.DAL.Enums;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class LessonApprovalTests
{
    [Fact]
    public async Task Updating_an_approved_lesson_resets_it_to_pending_approval()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        var lesson = Seed.Lesson(db, course);
        lesson.ApprovalStatus = ContentApprovalStatus.Approved;
        await db.SaveChangesAsync();

        var service = new LessonService(db, NullLogger<LessonService>.Instance);
        var result = await service.UpdateAsync(lesson.LessonId, new LessonDto
        {
            CourseId = course.CourseId,
            Title = "Updated lesson",
            Content = "Updated content",
            OrderNumber = lesson.OrderNumber
        });

        Assert.True(result.Succeeded);
        Assert.Equal(ContentApprovalStatus.PendingApproval, lesson.ApprovalStatus);
    }

    [Fact]
    public async Task Students_cannot_read_lessons_pending_approval()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        var student = Seed.Student(db);
        var lesson = Seed.Lesson(db, course);
        lesson.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        Seed.Enroll(db, student, course);

        var service = new LessonService(db, NullLogger<LessonService>.Instance);
        var result = await service.GetForReadingAsync(student.Id, lesson.LessonId);

        Assert.Equal(LessonReadingStatus.NotFound, result.Status);
    }
}
