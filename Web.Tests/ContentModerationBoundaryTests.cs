using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL.DTOs;
using Web.BLL.ServicesImplement;
using Web.DAL.Enums;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class ContentModerationBoundaryTests
{
    [Fact]
    public async Task Students_cannot_enroll_in_courses_pending_approval()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var student = Seed.Student(db);
        var course = Seed.Course(db);
        course.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        await db.SaveChangesAsync();

        var service = new EnrollmentService(db, NullLogger<EnrollmentService>.Instance);
        var result = await service.EnrollAsync(student.Id, course.CourseId);

        Assert.False(result.Succeeded);
        Assert.Empty(db.Enrollments);
    }

    [Fact]
    public async Task Course_reviews_are_hidden_while_the_course_is_pending_approval()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var student = Seed.Student(db);
        var course = Seed.Course(db);
        course.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        Seed.Enroll(db, student, course);
        db.Reviews.Add(new Web.DAL.Entites.Review
        {
            UserId = student.Id,
            CourseId = course.CourseId,
            Rating = 5,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new ReviewService(db, NullLogger<ReviewService>.Instance);
        var result = await service.GetForCourseAsync(course.CourseId, null, 1, 12);

        Assert.Equal(0, result.ReviewCount);
        Assert.Empty(result.Reviews.Items);
    }

    [Fact]
    public async Task Students_cannot_submit_reviews_for_courses_pending_approval()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var student = Seed.Student(db);
        var course = Seed.Course(db);
        course.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        Seed.Enroll(db, student, course);
        await db.SaveChangesAsync();

        var service = new ReviewService(db, NullLogger<ReviewService>.Instance);
        var result = await service.SubmitAsync(student.Id, course.CourseId, 5, "Review");

        Assert.False(result.Succeeded);
        Assert.Empty(db.Reviews);
    }

    [Fact]
    public async Task Students_cannot_start_quizzes_for_lessons_pending_approval()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var student = Seed.Student(db);
        var course = Seed.Course(db);
        var lesson = Seed.Lesson(db, course);
        lesson.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        Seed.Enroll(db, student, course);
        Seed.Quiz(db, lesson);

        var progress = new LessonProgressService(db, new CertificateService(db, NullLogger<CertificateService>.Instance), NullLogger<LessonProgressService>.Instance);
        var service = new QuizService(db, progress, new CertificateService(db, NullLogger<CertificateService>.Instance), NullLogger<QuizService>.Instance);
        var result = await service.GetForTakingAsync(student.Id, lesson.LessonId);

        Assert.Equal(QuizAccessStatus.NotFound, result.Status);
    }

    [Fact]
    public async Task Students_cannot_submit_quizzes_for_lessons_pending_approval()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var student = Seed.Student(db);
        var course = Seed.Course(db);
        var lesson = Seed.Lesson(db, course);
        lesson.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        Seed.Enroll(db, student, course);
        Seed.Quiz(db, lesson);

        var progress = new LessonProgressService(db, new CertificateService(db, NullLogger<CertificateService>.Instance), NullLogger<LessonProgressService>.Instance);
        var service = new QuizService(db, progress, new CertificateService(db, NullLogger<CertificateService>.Instance), NullLogger<QuizService>.Instance);
        var result = await service.SubmitAsync(student.Id, new QuizSubmissionDto
        {
            LessonId = lesson.LessonId,
            Selected = new Dictionary<int, int>()
        });

        Assert.False(result.Succeeded);
        Assert.Empty(db.QuizAttempts);
    }

    [Fact]
    public async Task Students_cannot_complete_lessons_pending_approval()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var student = Seed.Student(db);
        var course = Seed.Course(db);
        var lesson = Seed.Lesson(db, course);
        lesson.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        Seed.Enroll(db, student, course);

        var service = new LessonProgressService(db, new CertificateService(db, NullLogger<CertificateService>.Instance), NullLogger<LessonProgressService>.Instance);
        var result = await service.MarkCompleteAsync(student.Id, lesson.LessonId);

        Assert.False(result.Succeeded);
        Assert.Empty(db.LessonProgresses);
    }

    [Fact]
    public async Task Student_dashboard_keeps_the_enrolled_course_but_hides_unapproved_lessons()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var student = Seed.Student(db);
        var course = Seed.Course(db);
        var lesson = Seed.Lesson(db, course);
        lesson.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        Seed.Enroll(db, student, course);

        var service = new LessonProgressService(db, new CertificateService(db, NullLogger<CertificateService>.Instance), NullLogger<LessonProgressService>.Instance);
        var result = await service.GetDashboardAsync(student.Id);

        var dashboardCourse = Assert.Single(result.Courses);
        Assert.Equal(course.CourseId, dashboardCourse.CourseId);
        Assert.Equal(0, dashboardCourse.LessonCount);
    }
}
