using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.EntityFrameworkCore;
using Web.BLL;
using Web.BLL.DTOs;
using Web.BLL.ServicesImplement;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Entites;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class Phase3InstructorContentTests
{
    [Fact]
    public async Task Instructor_cannot_view_or_edit_another_instructors_course()
    {
        using var testDb = TestDb.Create();
        AddInstructor(testDb.Db, "instructor-a");
        AddInstructor(testDb.Db, "instructor-b");
        var course = Seed.Course(testDb.Db);
        course.InstructorId = "instructor-b";
        await testDb.Db.SaveChangesAsync();

        var service = new CourseService(testDb.Db, NullLogger<CourseService>.Instance);
        var getMethod = typeof(ICourseService).GetMethod("GetForInstructorEditAsync");
        Assert.NotNull(getMethod);
        var getTask = (Task<CourseDto?>)getMethod.Invoke(
            service,
            new object[] { "instructor-a", course.CourseId, CancellationToken.None })!;
        Assert.Null(await getTask);

        var updateMethod = typeof(ICourseService).GetMethod("UpdateForInstructorAsync");
        Assert.NotNull(updateMethod);
        var updateTask = (Task<OperationResult>)updateMethod.Invoke(
            service,
            new object[]
            {
                "instructor-a",
                course.CourseId,
                new CourseDto { Title = "Unauthorized edit", CategoryId = course.CategoryId },
                CancellationToken.None
            })!;
        Assert.False((await updateTask).Succeeded);
        Assert.Equal("Test course", await testDb.Db.Courses
            .AsNoTracking()
            .Where(item => item.CourseId == course.CourseId)
            .Select(item => item.Title)
            .SingleAsync());
    }

    [Fact]
    public async Task Instructor_cannot_create_a_lesson_in_another_instructors_course()
    {
        using var testDb = TestDb.Create();
        AddInstructor(testDb.Db, "instructor-a");
        AddInstructor(testDb.Db, "instructor-b");
        var course = Seed.Course(testDb.Db);
        course.InstructorId = "instructor-b";
        await testDb.Db.SaveChangesAsync();

        var service = new LessonService(testDb.Db, NullLogger<LessonService>.Instance);
        var createMethod = typeof(ILessonService).GetMethod("CreateForInstructorAsync");
        Assert.NotNull(createMethod);
        var createTask = (Task<OperationResult>)createMethod.Invoke(
            service,
            new object[]
            {
                "instructor-a",
                new LessonDto { CourseId = course.CourseId, Title = "Blocked", Content = "Text", OrderNumber = 1 },
                CancellationToken.None
            })!;

        Assert.False((await createTask).Succeeded);
        Assert.Equal(0, await testDb.Db.Lessons.CountAsync());
    }

    [Fact]
    public async Task Instructor_lesson_creation_persists_the_free_preview_choice()
    {
        using var testDb = TestDb.Create();
        AddInstructor(testDb.Db, "instructor-a");
        var course = Seed.Course(testDb.Db);
        course.InstructorId = "instructor-a";
        await testDb.Db.SaveChangesAsync();

        var previewProperty = typeof(LessonDto).GetProperty("IsFreePreview");
        Assert.NotNull(previewProperty);
        var dto = new LessonDto { CourseId = course.CourseId, Title = "Preview", Content = "Text", OrderNumber = 1 };
        previewProperty.SetValue(dto, true);

        var service = new LessonService(testDb.Db, NullLogger<LessonService>.Instance);
        var createMethod = typeof(ILessonService).GetMethod("CreateForInstructorAsync");
        Assert.NotNull(createMethod);
        var createTask = (Task<OperationResult>)createMethod.Invoke(
            service,
            new object[] { "instructor-a", dto, CancellationToken.None })!;

        Assert.True((await createTask).Succeeded);
        Assert.True(await testDb.Db.Lessons
            .AsNoTracking()
            .Where(item => item.CourseId == course.CourseId)
            .Select(item => item.IsFreePreview)
            .SingleAsync());
    }

    [Fact]
    public async Task Instructor_cannot_edit_a_quiz_in_another_instructors_course()
    {
        using var testDb = TestDb.Create();
        AddInstructor(testDb.Db, "instructor-a");
        AddInstructor(testDb.Db, "instructor-b");
        var course = Seed.Course(testDb.Db);
        course.InstructorId = "instructor-b";
        await testDb.Db.SaveChangesAsync();
        var lesson = Seed.Lesson(testDb.Db, course);
        var quiz = Seed.Quiz(testDb.Db, lesson);

        var service = new QuizAdminService(testDb.Db, NullLogger<QuizAdminService>.Instance);
        var getMethod = typeof(IQuizAdminService).GetMethod("GetForInstructorEditAsync");
        Assert.NotNull(getMethod);
        var getTask = (Task<QuizEditDto?>)getMethod.Invoke(
            service,
            new object[] { "instructor-a", lesson.LessonId, CancellationToken.None })!;
        Assert.Null(await getTask);

        var saveMethod = typeof(IQuizAdminService).GetMethod("SaveForInstructorAsync");
        Assert.NotNull(saveMethod);
        var saveTask = (Task<OperationResult>)saveMethod.Invoke(
            service,
            new object[]
            {
                "instructor-a",
                new QuizEditDto
                {
                    LessonId = lesson.LessonId,
                    Questions = new List<QuizQuestionEditDto>
                    {
                        new() { Text = "Unauthorized", Answers = new List<string> { "A", "B" }, CorrectIndex = 0 }
                    }
                },
                CancellationToken.None
            })!;

        Assert.False((await saveTask).Succeeded);
        Assert.Equal("Question 1", await testDb.Db.QuizQuestions
            .AsNoTracking()
            .Where(question => question.QuizId == quiz.QuizId)
            .OrderBy(question => question.OrderNumber)
            .Select(question => question.Text)
            .FirstAsync());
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
