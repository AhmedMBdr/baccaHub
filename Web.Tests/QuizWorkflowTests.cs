using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL;
using Web.BLL.DTOs;
using Web.BLL.ServicesImplement;
using Web.DAL.Entites;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class QuizWorkflowTests
{
    [Fact]
    public void Quiz_rules_and_video_urls_are_bounded()
    {
        Assert.Equal(66, QuizRules.ScorePercent(2, 3));
        Assert.Equal(70, QuizRules.ScorePercent(7, 10));
        Assert.Equal(0, QuizRules.ScorePercent(0, 0));
        Assert.True(QuizRules.IsPassing(70));
        Assert.False(QuizRules.IsPassing(69));
        Assert.Equal("https://www.youtube-nocookie.com/embed/dQw4w9WgXcQ", YoutubeVideoUrl.ToEmbedUrl("https://youtu.be/dQw4w9WgXcQ"));
        Assert.Null(YoutubeVideoUrl.ToEmbedUrl("https://youtube.com.evil.example/watch?v=dQw4w9WgXcQ"));
        Assert.Equal("%100\\%\\_\\[a]%", LikePattern.Contains("100%_[a]"));
        Assert.Equal((1, 50), Paging.Normalize(0, 500));
    }

    [Fact]
    public async Task Quiz_submit_scores_enforces_completion_and_returns_feedback_without_leaking_on_take()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        var lesson = Seed.Lesson(db, course);
        var student = Seed.Student(db);
        var enrollment = Seed.Enroll(db, student, course);
        var quiz = Seed.Quiz(db, lesson);
        var progress = new LessonProgressService(db, new CertificateService(db, NullLogger<CertificateService>.Instance), NullLogger<LessonProgressService>.Instance);
        var service = new QuizService(db, progress, new CertificateService(db, NullLogger<CertificateService>.Instance), NullLogger<QuizService>.Instance);

        var blockedCompletion = await progress.MarkCompleteAsync(student.Id, lesson.LessonId);
        Assert.False(blockedCompletion.Succeeded);
        Assert.False(await db.LessonProgresses.AnyAsync());

        var take = await service.GetForTakingAsync(student.Id, lesson.LessonId);
        Assert.Equal(QuizAccessStatus.Ok, take.Status);
        Assert.All(take.Quiz!.Questions.SelectMany(question => question.Answers), answer =>
            Assert.DoesNotContain("Correct", answer.GetType().GetProperties().Select(property => property.Name)));

        var passed = await service.SubmitAsync(student.Id, new QuizSubmissionDto
        {
            LessonId = lesson.LessonId,
            Selected = take.Quiz.Questions.ToDictionary(question => question.QuestionId, question => question.Answers[0].AnswerId)
        });
        Assert.True(passed.Succeeded);
        Assert.True(passed.Result!.Passed);
        Assert.Equal(100, passed.Result.ScorePercent);
        Assert.True(passed.Result.LessonCompleted);
        Assert.True(await db.LessonProgresses.AnyAsync(item => item.EnrollmentId == enrollment.EnrollmentId && item.IsCompleted));
        Assert.Contains(passed.Result.Questions.SelectMany(question => question.Answers), answer => answer.IsCorrect);

        var failed = await service.SubmitAsync(student.Id, new QuizSubmissionDto
        {
            LessonId = lesson.LessonId,
            Selected = take.Quiz.Questions.Take(2).ToDictionary(question => question.QuestionId, question => question.Answers[0].AnswerId)
        });
        Assert.True(failed.Succeeded);
        Assert.False(failed.Result!.Passed);
        Assert.Equal(66, failed.Result.ScorePercent);
        Assert.Contains(failed.Result.Questions.SelectMany(question => question.Answers), answer => answer.IsCorrect && !answer.IsSelected);
        Assert.Equal(2, await db.QuizAttempts.CountAsync());
    }

    [Fact]
    public async Task Replaced_quiz_rejects_stale_answers_and_course_delete_removes_student_records()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        var lesson = Seed.Lesson(db, course);
        var student = Seed.Student(db);
        var enrollment = Seed.Enroll(db, student, course);
        Seed.Quiz(db, lesson, 1);
        var adminService = new QuizAdminService(db, NullLogger<QuizAdminService>.Instance);
        var oldTake = new QuizService(db, new LessonProgressService(db, new CertificateService(db, NullLogger<CertificateService>.Instance), NullLogger<LessonProgressService>.Instance), new CertificateService(db, NullLogger<CertificateService>.Instance), NullLogger<QuizService>.Instance);
        var stale = await oldTake.GetForTakingAsync(student.Id, lesson.LessonId);
        var replacement = await adminService.SaveAsync(new QuizEditDto
        {
            LessonId = lesson.LessonId,
            Questions = new List<QuizQuestionEditDto>
            {
                new() { Text = "New question", Answers = new() { "Yes", "No" }, CorrectIndex = 0 }
            }
        });
        Assert.True(replacement.Succeeded);
        var staleResult = await oldTake.SubmitAsync(student.Id, new QuizSubmissionDto
        {
            LessonId = lesson.LessonId,
            Selected = stale.Quiz!.Questions.ToDictionary(question => question.QuestionId, question => question.Answers[0].AnswerId)
        });
        Assert.False(staleResult.Succeeded);
        Assert.Empty(await db.QuizAttempts.ToListAsync());

        var quiz = await db.Quizzes.SingleAsync();
        db.QuizAttempts.Add(new QuizAttempt
        {
            QuizId = quiz.QuizId,
            EnrollmentId = enrollment.EnrollmentId,
            CorrectCount = 1,
            TotalCount = 1,
            ScorePercent = 100,
            Passed = true,
            AttemptedAt = DateTime.UtcNow
        });
        db.LessonProgresses.Add(new LessonProgress
        {
            EnrollmentId = enrollment.EnrollmentId,
            LessonId = lesson.LessonId,
            IsCompleted = true,
            CompletedAt = DateTime.UtcNow
        });
        db.Reviews.Add(new Review
        {
            UserId = student.Id,
            CourseId = course.CourseId,
            Rating = 5,
            CreatedAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync();

        var courseService = new CourseService(db, NullLogger<CourseService>.Instance);
        var deleted = await courseService.DeleteAsync(course.CourseId);
        Assert.True(deleted.Succeeded);
        Assert.False(await db.Courses.AnyAsync());
        Assert.False(await db.Lessons.AnyAsync());
        Assert.False(await db.Enrollments.AnyAsync());
        Assert.False(await db.LessonProgresses.AnyAsync());
        Assert.False(await db.Reviews.AnyAsync());
        Assert.False(await db.Quizzes.AnyAsync());
        Assert.False(await db.QuizAttempts.AnyAsync());
        Assert.True(await db.Users.AnyAsync(user => user.Id == student.Id));
    }
}
