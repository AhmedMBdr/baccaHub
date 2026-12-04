using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entites;

namespace Web.BLL.ServicesImplement;

public sealed class QuizAdminService : IQuizAdminService
{
    private readonly EcommerceDbContext _context;
    private readonly ILogger<QuizAdminService> _logger;

    public QuizAdminService(EcommerceDbContext context, ILogger<QuizAdminService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<QuizEditDto?> GetForEditAsync(int lessonId, CancellationToken cancellationToken = default)
    {
        var lesson = await _context.Lessons.AsNoTracking()
            .Where(item => item.LessonId == lessonId)
            .Select(item => new { item.LessonId, item.CourseId, item.Title })
            .FirstOrDefaultAsync(cancellationToken);
        if (lesson is null) return null;

        var quiz = await _context.Quizzes.AsNoTracking()
            .Include(item => item.Questions.OrderBy(question => question.OrderNumber))
            .ThenInclude(question => question.Answers.OrderBy(answer => answer.OrderNumber))
            .FirstOrDefaultAsync(item => item.LessonId == lessonId, cancellationToken);

        return new QuizEditDto
        {
            LessonId = lesson.LessonId,
            CourseId = lesson.CourseId,
            LessonTitle = lesson.Title,
            Questions = quiz?.Questions.Select(question => new QuizQuestionEditDto
            {
                Text = question.Text,
                Answers = question.Answers.Select(answer => answer.Text).ToList(),
                CorrectIndex = question.Answers.ToList().FindIndex(answer => answer.IsCorrect)
            }).ToList() ?? new List<QuizQuestionEditDto>()
        };
    }

    public async Task<QuizEditDto?> GetForInstructorEditAsync(string instructorId, int lessonId, CancellationToken cancellationToken = default)
    {
        var lesson = await _context.Lessons.AsNoTracking()
            .Where(item => item.LessonId == lessonId && item.Course.InstructorId == instructorId)
            .Select(item => new { item.LessonId, item.CourseId, item.Title })
            .FirstOrDefaultAsync(cancellationToken);
        if (lesson is null) return null;

        var quiz = await _context.Quizzes.AsNoTracking()
            .Where(item => item.LessonId == lessonId && item.Lesson.Course.InstructorId == instructorId)
            .Include(item => item.Questions.OrderBy(question => question.OrderNumber))
            .ThenInclude(question => question.Answers.OrderBy(answer => answer.OrderNumber))
            .FirstOrDefaultAsync(cancellationToken);

        return new QuizEditDto
        {
            LessonId = lesson.LessonId,
            CourseId = lesson.CourseId,
            LessonTitle = lesson.Title,
            Questions = quiz?.Questions.Select(question => new QuizQuestionEditDto
            {
                Text = question.Text,
                Answers = question.Answers.Select(answer => answer.Text).ToList(),
                CorrectIndex = question.Answers.ToList().FindIndex(answer => answer.IsCorrect)
            }).ToList() ?? new List<QuizQuestionEditDto>()
        };
    }

    public Task<OperationResult> SaveAsync(QuizEditDto dto, CancellationToken cancellationToken = default)
    {
        return SaveCoreAsync(dto, null, cancellationToken);
    }

    public Task<OperationResult> SaveForInstructorAsync(string instructorId, QuizEditDto dto, CancellationToken cancellationToken = default)
    {
        return SaveCoreAsync(dto, instructorId, cancellationToken);
    }

    private async Task<OperationResult> SaveCoreAsync(QuizEditDto dto, string? instructorId, CancellationToken cancellationToken)
    {
        if (dto.Questions is null || dto.Questions.Count is < QuizRules.MinQuestions or > QuizRules.MaxQuestions)
            return InvalidQuiz();

        var lessons = _context.Lessons.Where(lesson => lesson.LessonId == dto.LessonId);
        if (instructorId is not null)
        {
            lessons = lessons.Where(lesson => lesson.Course.InstructorId == instructorId);
        }

        if (!await lessons.AnyAsync(cancellationToken))
            return new OperationResult(false, "الدرس غير موجود.");

        foreach (var question in dto.Questions)
        {
            if (string.IsNullOrWhiteSpace(question.Text) || question.Text.Trim().Length > QuizRules.MaxQuestionLength ||
                question.Answers is null || question.Answers.Count is < QuizRules.MinAnswers or > QuizRules.MaxAnswers ||
                question.CorrectIndex < 0 || question.CorrectIndex >= question.Answers.Count ||
                question.Answers.Any(answer => string.IsNullOrWhiteSpace(answer) || answer.Trim().Length > QuizRules.MaxAnswerLength))
                return InvalidQuiz();
        }

        var quizzes = _context.Quizzes.Where(item => item.LessonId == dto.LessonId);
        if (instructorId is not null)
        {
            quizzes = quizzes.Where(item => item.Lesson.Course.InstructorId == instructorId);
        }

        var quiz = await quizzes.Include(item => item.Questions)
            .FirstOrDefaultAsync(cancellationToken);
        if (quiz is null)
        {
            quiz = new Quiz { LessonId = dto.LessonId };
            _context.Quizzes.Add(quiz);
        }
        else
        {
            _context.QuizQuestions.RemoveRange(quiz.Questions);
        }

        quiz.Questions = dto.Questions.Select((question, questionIndex) => new QuizQuestion
        {
            Text = question.Text.Trim(),
            OrderNumber = questionIndex + 1,
            Answers = question.Answers.Select((answer, answerIndex) => new QuizAnswer
            {
                Text = answer.Trim(),
                IsCorrect = answerIndex == question.CorrectIndex,
                OrderNumber = answerIndex + 1
            }).ToList()
        }).ToList();

        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Saving quiz content failed for lesson {LessonId}.", dto.LessonId);
            return new OperationResult(false, "تعذر حفظ الاختبار الآن. تحقق من البيانات ثم حاول مجددًا.");
        }
    }

    public Task<OperationResult> DeleteAsync(int lessonId, CancellationToken cancellationToken = default)
    {
        return DeleteCoreAsync(lessonId, null, cancellationToken);
    }

    public Task<OperationResult> DeleteForInstructorAsync(string instructorId, int lessonId, CancellationToken cancellationToken = default)
    {
        return DeleteCoreAsync(lessonId, instructorId, cancellationToken);
    }

    private async Task<OperationResult> DeleteCoreAsync(int lessonId, string? instructorId, CancellationToken cancellationToken)
    {
        if (instructorId is not null && !await _context.Lessons.AnyAsync(
                lesson => lesson.LessonId == lessonId && lesson.Course.InstructorId == instructorId,
                cancellationToken))
        {
            return new OperationResult(false, "الدرس غير موجود.");
        }

        var quizzes = _context.Quizzes.Where(item => item.LessonId == lessonId);
        if (instructorId is not null)
        {
            quizzes = quizzes.Where(item => item.Lesson.Course.InstructorId == instructorId);
        }

        var quiz = await quizzes.FirstOrDefaultAsync(cancellationToken);
        if (quiz is null) return new OperationResult(true, null);
        if (await _context.QuizAttempts.AnyAsync(attempt => attempt.QuizId == quiz.QuizId, cancellationToken))
            return new OperationResult(false, "لا يمكن حذف اختبار بدأ الطلاب بمحاولته؛ يمكنك تعديل الأسئلة بدلاً من ذلك.");

        _context.Quizzes.Remove(quiz);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }
        catch (DbUpdateException exception)
        {
            _logger.LogError(exception, "Deleting quiz for lesson {LessonId} failed.", lessonId);
            return new OperationResult(false, "تعذر حذف الاختبار الآن.");
        }
    }

    private static OperationResult InvalidQuiz() => new(false, "يجب إدخال 1 إلى 50 سؤالًا، ولكل سؤال إجابتان إلى 6 إجابات وإجابة صحيحة واحدة.");
}
