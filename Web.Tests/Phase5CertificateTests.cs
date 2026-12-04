using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL.DTOs;
using Web.BLL.ServicesImplement;
using Web.DAL.Entites;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class Phase5CertificateTests
{
    [Fact]
    public async Task Certificate_is_issued_only_after_all_approved_lessons_and_quizzes_pass()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        var student = Seed.Student(db);
        var enrollment = Seed.Enroll(db, student, course);
        var quizLesson = Seed.Lesson(db, course, 1);
        var readingLesson = Seed.Lesson(db, course, 2);
        var quiz = Seed.Quiz(db, quizLesson);

        var certificates = new CertificateService(db, NullLogger<CertificateService>.Instance);
        var progress = new LessonProgressService(db, certificates, NullLogger<LessonProgressService>.Instance);
        var quizzes = new QuizService(db, progress, certificates, NullLogger<QuizService>.Instance);

        var readingCompleted = await progress.MarkCompleteAsync(student.Id, readingLesson.LessonId);
        Assert.True(readingCompleted.Succeeded);
        Assert.Empty(await db.Certificates.ToListAsync());

        var take = await quizzes.GetForTakingAsync(student.Id, quizLesson.LessonId);
        Assert.Equal(QuizAccessStatus.Ok, take.Status);
        var submitted = await quizzes.SubmitAsync(student.Id, new QuizSubmissionDto
        {
            LessonId = quizLesson.LessonId,
            Selected = take.Quiz!.Questions.ToDictionary(
                question => question.QuestionId, question => question.Answers[0].AnswerId)
        });
        Assert.True(submitted.Succeeded);
        Assert.True(submitted.Result!.Passed);
        Assert.True(submitted.Result.LessonCompleted);

        var certificate = await db.Certificates.SingleAsync();
        Assert.Equal(enrollment.EnrollmentId, certificate.EnrollmentId);
        Assert.Matches("^BH-\\d{4}-[0-9A-F]{8}$", certificate.CertificateCode);
        Assert.Contains(await db.Notifications.ToListAsync(), notification =>
            notification.UserId == student.Id &&
            notification.LinkUrl == $"/Certificates/View/{certificate.CertificateCode}");
        Assert.Single(await db.QuizAttempts.Where(attempt => attempt.QuizId == quiz.QuizId).ToListAsync());

        var again = await certificates.EnsureIssuedAsync(enrollment.EnrollmentId);
        Assert.NotNull(again);
        Assert.Equal(certificate.CertificateCode, again!.CertificateCode);
        Assert.Single(await db.Certificates.ToListAsync());
    }

    [Fact]
    public async Task Certificate_lookup_is_public_but_printable_view_is_limited_to_the_owner_or_admin()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        var instructor = Seed.Student(db);
        course.InstructorId = instructor.Id;
        await db.SaveChangesAsync();

        var student = Seed.Student(db);
        var enrollment = Seed.Enroll(db, student, course);
        var lesson = Seed.Lesson(db, course);
        var quiz = Seed.Quiz(db, lesson);
        db.LessonProgresses.Add(new LessonProgress
        {
            EnrollmentId = enrollment.EnrollmentId,
            LessonId = lesson.LessonId,
            IsCompleted = true,
            CompletedAt = DateTime.UtcNow
        });
        db.QuizAttempts.Add(new QuizAttempt
        {
            QuizId = quiz.QuizId,
            EnrollmentId = enrollment.EnrollmentId,
            CorrectCount = quiz.Questions.Count,
            TotalCount = quiz.Questions.Count,
            ScorePercent = 100,
            Passed = true,
            AttemptedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var service = new CertificateService(db, NullLogger<CertificateService>.Instance);
        var certificate = await service.EnsureIssuedAsync(enrollment.EnrollmentId);
        Assert.NotNull(certificate);

        var otherStudent = Seed.Student(db);
        Assert.NotNull(await service.GetForViewerAsync(student.Id, false, certificate!.CertificateCode));
        Assert.Null(await service.GetForViewerAsync(otherStudent.Id, false, certificate.CertificateCode));
        Assert.NotNull(await service.GetForViewerAsync(otherStudent.Id, true, certificate.CertificateCode));
        Assert.NotNull(await service.GetByCodeAsync(certificate.CertificateCode));
        Assert.Null(await service.GetByCodeAsync("BH-0000-00000000"));
    }
}
