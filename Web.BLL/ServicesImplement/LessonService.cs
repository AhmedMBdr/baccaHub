using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entites;

namespace Web.BLL.ServicesImplement
{
    public class LessonService : ILessonService
    {
        private readonly EcommerceDbContext _context;
        private readonly ILogger<LessonService> _logger;

        public LessonService(EcommerceDbContext context, ILogger<LessonService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IReadOnlyList<LessonDto>> GetByCourseForAdminAsync(int courseId, CancellationToken cancellationToken = default)
        {
            return await _context.Lessons
                .AsNoTracking()
                .Where(lesson => lesson.CourseId == courseId)
                .OrderBy(lesson => lesson.OrderNumber)
                .ThenBy(lesson => lesson.LessonId)
                .Select(lesson => new LessonDto
                {
                    LessonId = lesson.LessonId,
                    CourseId = lesson.CourseId,
                    Title = lesson.Title,
                    Content = lesson.Content,
                    VideoUrl = YoutubeVideoUrl.ToEmbedUrl(lesson.VideoUrl),
                    OrderNumber = lesson.OrderNumber
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<LessonDto?> GetForEditAsync(int id, CancellationToken cancellationToken = default)
        {
            return await _context.Lessons
                .AsNoTracking()
                .Where(lesson => lesson.LessonId == id)
                .Select(lesson => new LessonDto
                {
                    LessonId = lesson.LessonId,
                    CourseId = lesson.CourseId,
                    Title = lesson.Title,
                    Content = lesson.Content,
                    VideoUrl = YoutubeVideoUrl.ToEmbedUrl(lesson.VideoUrl),
                    OrderNumber = lesson.OrderNumber
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<LessonReadingDto> GetForReadingAsync(string userId, int lessonId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new LessonReadingDto { Status = LessonReadingStatus.NotFound };
            }

            var lessonReference = await _context.Lessons
                .AsNoTracking()
                .Where(lesson => lesson.LessonId == lessonId && lesson.Course.IsPublished)
                .Select(lesson => new
                {
                    lesson.CourseId,
                    lesson.OrderNumber
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (lessonReference is null)
            {
                return new LessonReadingDto { Status = LessonReadingStatus.NotFound };
            }

            var isEnrolled = await _context.Enrollments
                .AsNoTracking()
                .AnyAsync(enrollment =>
                    enrollment.UserId == userId &&
                    enrollment.CourseId == lessonReference.CourseId &&
                    enrollment.statues == EnrollmentStatuses.Active &&
                    enrollment.Course.IsPublished, cancellationToken);
            if (!isEnrolled)
            {
                return new LessonReadingDto
                {
                    Status = LessonReadingStatus.NotEnrolled,
                    CourseId = lessonReference.CourseId
                };
            }

            var lesson = await _context.Lessons
                .AsNoTracking()
                .Where(item => item.LessonId == lessonId && item.Course.IsPublished)
                .Select(item => new LessonReadingDto
                {
                    Status = LessonReadingStatus.Ok,
                    CourseId = item.CourseId,
                    LessonId = item.LessonId,
                    OrderNumber = item.OrderNumber,
                    Title = item.Title,
                    Content = item.Content,
                    VideoUrl = YoutubeVideoUrl.ToEmbedUrl(item.VideoUrl),
                    CourseTitle = item.Course.Title
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (lesson is null)
            {
                return new LessonReadingDto { Status = LessonReadingStatus.NotFound };
            }

            lesson.PreviousLessonId = await _context.Lessons
                .AsNoTracking()
                .Where(item => item.CourseId == lesson.CourseId && item.Course.IsPublished && item.OrderNumber < lesson.OrderNumber)
                .OrderByDescending(item => item.OrderNumber)
                .Select(item => (int?)item.LessonId)
                .FirstOrDefaultAsync(cancellationToken);
            lesson.NextLessonId = await _context.Lessons
                .AsNoTracking()
                .Where(item => item.CourseId == lesson.CourseId && item.Course.IsPublished && item.OrderNumber > lesson.OrderNumber)
                .OrderBy(item => item.OrderNumber)
                .Select(item => (int?)item.LessonId)
                .FirstOrDefaultAsync(cancellationToken);
            lesson.IsCompleted = await _context.LessonProgresses
                .AsNoTracking()
                .AnyAsync(progress =>
                    progress.LessonId == lessonId &&
                    progress.IsCompleted &&
                    progress.Enrollment.UserId == userId &&
                    progress.Enrollment.CourseId == lesson.CourseId &&
                    progress.Lesson.CourseId == lesson.CourseId, cancellationToken);
            lesson.HasQuiz = await _context.Quizzes.AsNoTracking().AnyAsync(quiz => quiz.LessonId == lessonId, cancellationToken);
            lesson.QuizPassed = lesson.HasQuiz && await _context.QuizAttempts.AsNoTracking().AnyAsync(attempt =>
                attempt.Quiz.LessonId == lessonId && attempt.Enrollment.UserId == userId &&
                attempt.Enrollment.CourseId == lesson.CourseId && attempt.Passed, cancellationToken);

            return lesson;
        }

        public async Task<int> GetNextOrderNumberAsync(int courseId, CancellationToken cancellationToken = default)
        {
            var highestOrder = await _context.Lessons
                .AsNoTracking()
                .Where(lesson => lesson.CourseId == courseId)
                .Select(lesson => (int?)lesson.OrderNumber)
                .MaxAsync(cancellationToken);
            return (highestOrder ?? 0) + 1;
        }

        public async Task<OperationResult> CreateAsync(LessonDto dto, CancellationToken cancellationToken = default)
        {
            if (dto.OrderNumber < 1)
            {
                return new OperationResult(false, "يجب أن يكون رقم الترتيب 1 أو أكثر.");
            }

            if (string.IsNullOrWhiteSpace(dto.Title) || string.IsNullOrWhiteSpace(dto.Content))
            {
                return new OperationResult(false, "عنوان الدرس ومحتواه مطلوبان.");
            }

            if (!await _context.Courses.AnyAsync(course => course.CourseId == dto.CourseId, cancellationToken))
            {
                return new OperationResult(false, "الكورس غير موجود.");
            }

            var videoUrl = YoutubeVideoUrl.ToEmbedUrl(dto.VideoUrl);
            if (!string.IsNullOrWhiteSpace(dto.VideoUrl) && videoUrl is null)
            {
                return new OperationResult(false, "أدخل رابط فيديو YouTube صالحًا.");
            }

            if (await OrderNumberExistsAsync(dto.CourseId, dto.OrderNumber, null, cancellationToken))
            {
                return DuplicateOrderResult();
            }

            _context.Lessons.Add(new Lesson
            {
                CourseId = dto.CourseId,
                Title = dto.Title.Trim(),
                Content = dto.Content,
                OrderNumber = dto.OrderNumber,
                VideoUrl = videoUrl
            });

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return new OperationResult(true, null);
            }
            catch (DbUpdateException exception)
            {
                _logger.LogWarning(exception, "Lesson creation failed for course {CourseId} and order {OrderNumber}.", dto.CourseId, dto.OrderNumber);
                if (await OrderNumberExistsAsync(dto.CourseId, dto.OrderNumber, null, cancellationToken))
                {
                    return DuplicateOrderResult();
                }

                _logger.LogError(exception, "Lesson creation failed for course {CourseId}.", dto.CourseId);
                return new OperationResult(false, "تعذر حفظ الدرس. يرجى المحاولة مرة أخرى.");
            }
        }

        public async Task<OperationResult> UpdateAsync(int id, LessonDto dto, CancellationToken cancellationToken = default)
        {
            var lesson = await _context.Lessons.FirstOrDefaultAsync(item => item.LessonId == id, cancellationToken);
            if (lesson is null)
            {
                return new OperationResult(false, "الدرس غير موجود.");
            }

            if (dto.OrderNumber < 1)
            {
                return new OperationResult(false, "يجب أن يكون رقم الترتيب 1 أو أكثر.");
            }

            if (string.IsNullOrWhiteSpace(dto.Title) || string.IsNullOrWhiteSpace(dto.Content))
            {
                return new OperationResult(false, "عنوان الدرس ومحتواه مطلوبان.");
            }

            var videoUrl = YoutubeVideoUrl.ToEmbedUrl(dto.VideoUrl);
            if (!string.IsNullOrWhiteSpace(dto.VideoUrl) && videoUrl is null)
            {
                return new OperationResult(false, "أدخل رابط فيديو YouTube صالحًا.");
            }

            if (await OrderNumberExistsAsync(lesson.CourseId, dto.OrderNumber, id, cancellationToken))
            {
                return DuplicateOrderResult();
            }

            lesson.Title = dto.Title.Trim();
            lesson.Content = dto.Content;
            lesson.VideoUrl = videoUrl;
            lesson.OrderNumber = dto.OrderNumber;

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return new OperationResult(true, null);
            }
            catch (DbUpdateException exception)
            {
                _logger.LogWarning(exception, "Lesson update failed for lesson {LessonId} and order {OrderNumber}.", id, dto.OrderNumber);
                if (await OrderNumberExistsAsync(lesson.CourseId, dto.OrderNumber, id, cancellationToken))
                {
                    return DuplicateOrderResult();
                }

                _logger.LogError(exception, "Lesson update failed for lesson {LessonId}.", id);
                return new OperationResult(false, "تعذر حفظ الدرس. يرجى المحاولة مرة أخرى.");
            }
        }

        public async Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var lesson = await _context.Lessons.FirstOrDefaultAsync(item => item.LessonId == id, cancellationToken);
            if (lesson is null)
            {
                return new OperationResult(false, "الدرس غير موجود.");
            }

            if (await _context.LessonProgresses.AnyAsync(progress => progress.LessonId == id, cancellationToken))
            {
                return new OperationResult(false, "لا يمكن حذف الدرس لارتباطه بسجلات تقدم.");
            }

            _context.Lessons.Remove(lesson);
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return new OperationResult(true, null);
            }
            catch (DbUpdateException exception)
            {
                if (await _context.LessonProgresses
                    .AsNoTracking()
                    .AnyAsync(progress => progress.LessonId == id, cancellationToken))
                {
                    return new OperationResult(false, "لا يمكن حذف الدرس لارتباطه بسجلات تقدم.");
                }

                _logger.LogError(exception, "Lesson deletion failed for lesson {LessonId}.", id);
                return new OperationResult(false, "تعذر حذف الدرس. يرجى المحاولة مرة أخرى.");
            }
        }

        private async Task<bool> OrderNumberExistsAsync(int courseId, int orderNumber, int? excludedLessonId, CancellationToken cancellationToken)
        {
            return await _context.Lessons.AnyAsync(lesson =>
                lesson.CourseId == courseId &&
                lesson.OrderNumber == orderNumber &&
                (!excludedLessonId.HasValue || lesson.LessonId != excludedLessonId.Value), cancellationToken);
        }

        private static OperationResult DuplicateOrderResult()
        {
            return new OperationResult(false, "رقم الترتيب مستخدم بالفعل في هذا الكورس.");
        }
    }
}