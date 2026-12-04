using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entites;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement
{
    public class LessonProgressService : ILessonProgressService
    {
        private readonly EcommerceDbContext _context;
        private readonly ICertificateService _certificateService;
        private readonly ILogger<LessonProgressService> _logger;

        public LessonProgressService(
            EcommerceDbContext context,
            ICertificateService certificateService,
            ILogger<LessonProgressService> logger)
        {
            _context = context;
            _certificateService = certificateService;
            _logger = logger;
        }

        public async Task<OperationResult> MarkCompleteAsync(string userId, int lessonId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new OperationResult(false, "تعذر تحديد حساب الطالب.");
            }

            var courseId = await _context.Lessons
                .AsNoTracking()
                .Where(lesson =>
                    lesson.LessonId == lessonId &&
                    lesson.Course.IsPublished &&
                    lesson.ApprovalStatus == ContentApprovalStatus.Approved)
                .Select(lesson => (int?)lesson.CourseId)
                .FirstOrDefaultAsync(cancellationToken);
            if (!courseId.HasValue)
            {
                return new OperationResult(false, "الدرس غير متاح.");
            }

            var enrollmentId = await _context.Enrollments
                .AsNoTracking()
                .Where(enrollment =>
                    enrollment.UserId == userId &&
                    enrollment.CourseId == courseId.Value &&
                    enrollment.statues == EnrollmentStatuses.Active &&
                    enrollment.Course.IsPublished)
                .Select(enrollment => (int?)enrollment.EnrollmentId)
                .FirstOrDefaultAsync(cancellationToken);
            if (!enrollmentId.HasValue)
            {
                return new OperationResult(false, "يجب الاشتراك في الكورس قبل إكمال الدرس.");
            }

            var progress = await _context.LessonProgresses
                .FirstOrDefaultAsync(item => item.EnrollmentId == enrollmentId.Value && item.LessonId == lessonId, cancellationToken);
            if (progress?.IsCompleted == true)
            {
                await TryIssueCertificateAsync(enrollmentId.Value, cancellationToken);
                return new OperationResult(true, null);
            }

            var quizId = await _context.Quizzes.AsNoTracking()
                .Where(quiz => quiz.LessonId == lessonId)
                .Select(quiz => (int?)quiz.QuizId)
                .FirstOrDefaultAsync(cancellationToken);
            if (quizId.HasValue && !await _context.QuizAttempts.AsNoTracking().AnyAsync(attempt =>
                    attempt.QuizId == quizId.Value && attempt.EnrollmentId == enrollmentId.Value && attempt.Passed, cancellationToken))
            {
                return new OperationResult(false, "يجب اجتياز اختبار الدرس قبل تسجيل إكماله.");
            }

            LessonProgress? newProgress = null;
            if (progress is null)
            {
                newProgress = new LessonProgress
                {
                    EnrollmentId = enrollmentId.Value,
                    LessonId = lessonId,
                    IsCompleted = true,
                    CompletedAt = DateTime.UtcNow
                };
                _context.LessonProgresses.Add(newProgress);
            }
            else
            {
                progress.IsCompleted = true;
                progress.CompletedAt = DateTime.UtcNow;
            }

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                await TryIssueCertificateAsync(enrollmentId.Value, cancellationToken);
                return new OperationResult(true, null);
            }
            catch (DbUpdateException exception)
            {
                if (newProgress is not null)
                {
                    _context.Entry(newProgress).State = EntityState.Detached;
                }

                var completionExists = await _context.LessonProgresses
                    .AsNoTracking()
                    .AnyAsync(item =>
                        item.EnrollmentId == enrollmentId.Value &&
                        item.LessonId == lessonId &&
                        item.IsCompleted, cancellationToken);
                if (completionExists)
                {
                    return new OperationResult(true, null);
                }

                _logger.LogError(exception, "Completing lesson {LessonId} failed for user {UserId}.", lessonId, userId);
                return new OperationResult(false, "تعذر حفظ تقدم الدرس الآن. حاول مرة أخرى.");
            }
        }

        public async Task<IReadOnlyList<int>> GetCompletedLessonIdsAsync(string userId, int courseId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Array.Empty<int>();
            }

            return await _context.LessonProgresses
                .AsNoTracking()
                .Where(progress =>
                    progress.IsCompleted &&
                    progress.Enrollment.UserId == userId &&
                    progress.Enrollment.CourseId == courseId &&
                    progress.Enrollment.statues == EnrollmentStatuses.Active &&
                    progress.Enrollment.Course.IsPublished &&
                    progress.Lesson.CourseId == courseId &&
                    progress.Lesson.ApprovalStatus == ContentApprovalStatus.Approved)
                .OrderBy(progress => progress.Lesson.OrderNumber)
                .Select(progress => progress.LessonId)
                .ToListAsync(cancellationToken);
        }

        public async Task<StudentDashboardDto> GetDashboardAsync(string userId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new StudentDashboardDto();
            }

            var courses = await _context.Enrollments
                .AsNoTracking()
                .Where(enrollment =>
                    enrollment.UserId == userId &&
                    enrollment.statues == EnrollmentStatuses.Active &&
                    enrollment.Course.IsPublished)
                .OrderByDescending(enrollment => enrollment.EnrollmentDate)
                .ThenBy(enrollment => enrollment.Course.Title)
                .Select(enrollment => new StudentDashboardCourseDto
                {
                    CourseId = enrollment.CourseId,
                    Title = enrollment.Course.Title,
                    CategoryName = enrollment.Course.Category.CategoryName,
                    LessonCount = enrollment.Course.Lessons.Count(lesson =>
                        lesson.ApprovalStatus == ContentApprovalStatus.Approved)
                })
                .ToListAsync(cancellationToken);

            if (courses.Count == 0)
            {
                return new StudentDashboardDto();
            }

            var courseIds = courses.Select(course => course.CourseId).ToArray();
            var lessonStates = await _context.Lessons
                .AsNoTracking()
                .Where(lesson =>
                    courseIds.Contains(lesson.CourseId) &&
                    lesson.Course.IsPublished &&
                    lesson.ApprovalStatus == ContentApprovalStatus.Approved)
                .OrderBy(lesson => lesson.CourseId)
                .ThenBy(lesson => lesson.OrderNumber)
                .Select(lesson => new LessonCompletionState
                {
                    CourseId = lesson.CourseId,
                    LessonId = lesson.LessonId,
                    OrderNumber = lesson.OrderNumber,
                    Title = lesson.Title,
                    HasQuiz = lesson.Quiz != null,
                    QuizPassed = lesson.Quiz != null && _context.QuizAttempts.Any(attempt =>
                        attempt.QuizId == lesson.Quiz.QuizId && attempt.Enrollment.UserId == userId &&
                        attempt.Enrollment.CourseId == lesson.CourseId && attempt.Passed),
                    IsCompleted = lesson.LessonProgresses.Any(progress =>
                        progress.IsCompleted &&
                        progress.Enrollment.UserId == userId &&
                        progress.Enrollment.CourseId == lesson.CourseId &&
                        progress.Enrollment.statues == EnrollmentStatuses.Active &&
                        progress.Enrollment.Course.IsPublished)
                })
                .ToListAsync(cancellationToken);

            foreach (var course in courses)
            {
                var courseLessons = lessonStates.Where(lesson => lesson.CourseId == course.CourseId).ToList();
                course.LessonCount = courseLessons.Count;
                course.CompletedLessonCount = courseLessons.Count(lesson => lesson.IsCompleted);
                course.ProgressPercentage = GetPercentage(course.CompletedLessonCount, course.LessonCount);
                var nextLesson = courseLessons.FirstOrDefault(lesson => !lesson.IsCompleted);
                course.NextLessonId = nextLesson?.LessonId;
                course.NextLessonTitle = nextLesson?.Title;
                course.ContinueLessonId = nextLesson?.LessonId;
                course.NextAction = nextLesson is null
                    ? courseLessons.Count == 0 ? DashboardNextAction.None : DashboardNextAction.CourseComplete
                    : nextLesson.HasQuiz && !nextLesson.QuizPassed ? DashboardNextAction.TakeQuiz : DashboardNextAction.ContinueLesson;
            }

            var totalLessonCount = lessonStates.Count;
            var completedLessonCount = lessonStates.Count(lesson => lesson.IsCompleted);
            return new StudentDashboardDto
            {
                EnrolledCourseCount = courses.Count,
                CompletedLessonCount = completedLessonCount,
                OverallProgressPercentage = GetPercentage(completedLessonCount, totalLessonCount),
                Courses = courses
            };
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

        private static decimal GetPercentage(int completedCount, int totalCount)
        {
            return totalCount == 0
                ? 0m
                : Math.Round(completedCount * 100m / totalCount, 1, MidpointRounding.AwayFromZero);
        }

        private sealed class LessonCompletionState
        {
            public int CourseId { get; set; }
            public int LessonId { get; set; }
            public int OrderNumber { get; set; }
            public string Title { get; set; } = string.Empty;
            public bool HasQuiz { get; set; }
            public bool QuizPassed { get; set; }
            public bool IsCompleted { get; set; }
        }
    }
}