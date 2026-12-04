using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entites;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement;

public sealed class QuizService : IQuizService
{
    private const string ChangedMessage = "تغير محتوى الاختبار. أعد فتح الاختبار وحاول مجددًا.";
    private readonly EcommerceDbContext _context;
    private readonly ILessonProgressService _progressService;
    private readonly ICertificateService _certificateService;
    private readonly ILogger<QuizService> _logger;

    public QuizService(
        EcommerceDbContext context,
        ILessonProgressService progressService,
        ICertificateService certificateService,
        ILogger<QuizService> logger)
    {
        _context = context;
        _progressService = progressService;
        _certificateService = certificateService;
        _logger = logger;
    }

    public async Task<QuizTakeResult> GetForTakingAsync(string userId, int lessonId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId)) return new QuizTakeResult { Status = QuizAccessStatus.NotFound };
        var lesson = await _context.Lessons.AsNoTracking()
            .Where(item =>
                item.LessonId == lessonId &&
                item.Course.IsPublished &&
                item.ApprovalStatus == ContentApprovalStatus.Approved)
            .Select(item => new { item.LessonId, LessonTitle = item.Title, item.CourseId })
            .FirstOrDefaultAsync(cancellationToken);
        if (lesson is null) return new QuizTakeResult { Status = QuizAccessStatus.NotFound };

        var enrolled = await _context.Enrollments.AsNoTracking().AnyAsync(enrollment =>
            enrollment.UserId == userId && enrollment.CourseId == lesson.CourseId &&
            enrollment.statues == EnrollmentStatuses.Active && enrollment.Course.IsPublished, cancellationToken);
        if (!enrolled) return new QuizTakeResult { Status = QuizAccessStatus.NotEnrolled, CourseId = lesson.CourseId };

        var quiz = await _context.Quizzes.AsNoTracking()
            .Include(item => item.Questions.OrderBy(question => question.OrderNumber))
            .ThenInclude(question => question.Answers.OrderBy(answer => answer.OrderNumber))
            .FirstOrDefaultAsync(item => item.LessonId == lessonId, cancellationToken);
        if (quiz is null) return new QuizTakeResult { Status = QuizAccessStatus.NoQuiz, CourseId = lesson.CourseId };

        return new QuizTakeResult
        {
            Status = QuizAccessStatus.Ok,
            CourseId = lesson.CourseId,
            Quiz = new QuizTakeDto
            {
                QuizId = quiz.QuizId,
                LessonId = lesson.LessonId,
                LessonTitle = lesson.LessonTitle,
                CourseId = lesson.CourseId,
                PassingPercent = QuizRules.PassingPercent,
                Questions = quiz.Questions.Select(question => new QuizTakeQuestionDto
                {
                    QuestionId = question.QuizQuestionId,
                    Text = question.Text,
                    Answers = question.Answers.Select(answer => new QuizTakeAnswerDto
                    {
                        AnswerId = answer.QuizAnswerId,
                        Text = answer.Text
                    }).ToList()
                }).ToList()
            }
        };
    }

    public async Task<QuizSubmissionResult> SubmitAsync(string userId, QuizSubmissionDto submission, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId)) return Failed("تعذر تحديد حساب الطالب.");
        var quiz = await _context.Quizzes
            .Include(item => item.Lesson)
            .ThenInclude(lesson => lesson.Course)
            .Include(item => item.Questions.OrderBy(question => question.OrderNumber))
            .ThenInclude(question => question.Answers.OrderBy(answer => answer.OrderNumber))
            .FirstOrDefaultAsync(item =>
                item.LessonId == submission.LessonId &&
                item.Lesson.Course.IsPublished &&
                item.Lesson.ApprovalStatus == ContentApprovalStatus.Approved, cancellationToken);
        if (quiz is null) return Failed(ChangedMessage);

        var enrollment = await _context.Enrollments.FirstOrDefaultAsync(item =>
            item.UserId == userId && item.CourseId == quiz.Lesson.CourseId &&
            item.statues == EnrollmentStatuses.Active && item.Course.IsPublished, cancellationToken);
        if (enrollment is null) return Failed("يجب الاشتراك في الكورس قبل حل الاختبار.");
        if (submission.Selected is null) return Failed(ChangedMessage);

        var questionsById = quiz.Questions.ToDictionary(question => question.QuizQuestionId);
        foreach (var selection in submission.Selected)
        {
            if (!questionsById.TryGetValue(selection.Key, out var question) ||
                !question.Answers.Any(answer => answer.QuizAnswerId == selection.Value))
                return Failed(ChangedMessage);
        }

        var correctCount = quiz.Questions.Count(question =>
            submission.Selected.TryGetValue(question.QuizQuestionId, out var answerId) &&
            question.Answers.Any(answer => answer.QuizAnswerId == answerId && answer.IsCorrect));
        var score = QuizRules.ScorePercent(correctCount, quiz.Questions.Count);
        var passed = QuizRules.IsPassing(score);
        _context.QuizAttempts.Add(new QuizAttempt
        {
            QuizId = quiz.QuizId,
            EnrollmentId = enrollment.EnrollmentId,
            CorrectCount = correctCount,
            TotalCount = quiz.Questions.Count,
            ScorePercent = score,
            Passed = passed,
            AttemptedAt = DateTime.UtcNow
        });

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogWarning(exception, "Quiz attempt could not be saved for lesson {LessonId}.", submission.LessonId);
            return Failed(ChangedMessage);
        }

        var result = new QuizResultDto
        {
            LessonId = quiz.LessonId,
            CourseId = quiz.Lesson.CourseId,
            CorrectCount = correctCount,
            TotalCount = quiz.Questions.Count,
            ScorePercent = score,
            PassingPercent = QuizRules.PassingPercent,
            Passed = passed,
            LessonCompleted = false,
            Questions = quiz.Questions.Select(question => new QuizResultQuestionDto
            {
                Text = question.Text,
                Answers = question.Answers.Select(answer => new QuizResultAnswerDto
                {
                    Text = answer.Text,
                    IsCorrect = answer.IsCorrect,
                    IsSelected = submission.Selected.TryGetValue(question.QuizQuestionId, out var selectedId) && selectedId == answer.QuizAnswerId
                }).ToList()
            }).ToList()
        };

        if (passed)
        {
            var completion = await _progressService.MarkCompleteAsync(userId, quiz.LessonId, cancellationToken);
            result.LessonCompleted = completion.Succeeded;
            if (completion.Succeeded)
            {
                await TryIssueCertificateAsync(enrollment.EnrollmentId, cancellationToken);
            }
        }

        return new QuizSubmissionResult { Succeeded = true, Result = result };
    }

    private async Task TryIssueCertificateAsync(int enrollmentId, CancellationToken cancellationToken)
    {
        try
        {
            await _certificateService.EnsureIssuedAsync(enrollmentId, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger.LogError(exception, "Issuing a certificate for enrollment {EnrollmentId} failed.", enrollmentId);
        }
    }

    private static QuizSubmissionResult Failed(string message) => new() { Succeeded = false, Error = message };
}
