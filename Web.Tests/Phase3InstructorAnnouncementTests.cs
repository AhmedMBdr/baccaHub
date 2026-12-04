using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Entites;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class Phase3InstructorAnnouncementTests
{
    [Fact]
    public async Task Instructor_cannot_read_or_create_announcements_for_another_instructors_course()
    {
        using var testDb = TestDb.Create();
        AddInstructor(testDb.Db, "instructor-a");
        AddInstructor(testDb.Db, "instructor-b");
        var course = Seed.Course(testDb.Db);
        course.InstructorId = "instructor-b";
        testDb.Db.CourseAnnouncements.Add(new CourseAnnouncement
        {
            CourseId = course.CourseId,
            InstructorId = "instructor-b",
            Title = "Private announcement",
            Body = "Private body",
            CreatedAt = DateTime.UtcNow
        });
        await testDb.Db.SaveChangesAsync();

        var serviceType = typeof(ICourseService).Assembly.GetType(
            "Web.BLL.ServicesImplement.CourseAnnouncementService");
        Assert.NotNull(serviceType);
        var serviceInterface = typeof(ICourseService).Assembly.GetType(
            "Web.BLL.ServicesInterfaces.ICourseAnnouncementService");
        Assert.NotNull(serviceInterface);
        var service = Activator.CreateInstance(serviceType, testDb.Db)!;

        var getMethod = serviceInterface.GetMethod("GetForInstructorAsync");
        Assert.NotNull(getMethod);
        var getTask = (Task)getMethod.Invoke(
            service,
            new object[] { "instructor-a", course.CourseId, CancellationToken.None })!;
        await getTask;
        var announcements = (System.Collections.IEnumerable)getTask.GetType().GetProperty("Result")!.GetValue(getTask)!;
        Assert.Empty(announcements.Cast<object>());

        var createMethod = serviceInterface.GetMethod("CreateForInstructorAsync");
        Assert.NotNull(createMethod);
        var createTask = (Task<Web.BLL.DTOs.OperationResult>)createMethod.Invoke(
            service,
            new object[]
            {
                "instructor-a",
                course.CourseId,
                "Unauthorized",
                "Should not be saved",
                CancellationToken.None
            })!;
        Assert.False((await createTask).Succeeded);
        Assert.Equal(1, await testDb.Db.CourseAnnouncements.CountAsync());
    }

    private static void AddInstructor(Web.DAL.Context.EcommerceDbContext db, string id)
    {
        db.Users.Add(new User
        {
            Id = id,
            UserName = id,
            NormalizedUserName = id.ToUpperInvariant(),
            Email = $"{id}@example.test",
            NormalizedEmail = $"{id.ToUpperInvariant()}@EXAMPLE.TEST",
            FullName = id
        });
        db.SaveChanges();
    }
}
