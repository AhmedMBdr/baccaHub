using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement
{
    public class LessonService : ILessonService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<LessonService> _logger;
        private readonly INotificationService? _notificationService;

        public LessonService(
            AppDbContext context,
            ILogger<LessonService> logger,
            INotificationService? notificationService = null)
        {
            _context = context;
            _logger = logger;
            _notificationService = notificationService;
        }

        public async Task<IReadOnlyList<LessonDto>> GetByCourseAsync(ActorContext actor, int courseId, CancellationToken cancellationToken = default)
        {
            var lessons = _context.Lessons
                .AsNoTracking()
                .Where(lesson => lesson.CourseId == courseId);
            if (!actor.IsAdmin)
            {
                lessons = lessons.Where(lesson => lesson.Course.InstructorId == actor.InstructorId);
            }

            return await lessons
                .OrderBy(lesson => lesson.OrderNumber)
                .ThenBy(lesson => lesson.LessonId)
                .Select(lesson => new LessonDto
                {
                    LessonId = lesson.LessonId,
                    CourseId = lesson.CourseId,
                    Title = lesson.Title,
                    Content = lesson.Content,
                    VideoUrl = VideoUrl.ToEmbedUrl(lesson.VideoUrl),
                    OrderNumber = lesson.OrderNumber,
                    IsFreePreview = lesson.IsFreePreview,
                    ApprovalStatus = lesson.ApprovalStatus,
                    RejectionReason = lesson.RejectionReason
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<LessonDto?> GetForEditAsync(ActorContext actor, int id, CancellationToken cancellationToken = default)
        {
            var lessons = _context.Lessons
                .AsNoTracking()
                .Where(lesson => lesson.LessonId == id);
            if (!actor.IsAdmin)
            {
                lessons = lessons.Where(lesson => lesson.Course.InstructorId == actor.InstructorId);
            }

            return await lessons
                .Select(lesson => new LessonDto
                {
                    LessonId = lesson.LessonId,
                    CourseId = lesson.CourseId,
                    Title = lesson.Title,
                    Content = lesson.Content,
                    VideoUrl = VideoUrl.ToEmbedUrl(lesson.VideoUrl),
                    OrderNumber = lesson.OrderNumber,
                    IsFreePreview = lesson.IsFreePreview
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
                .Where(lesson =>
                    lesson.LessonId == lessonId &&
                    lesson.ApprovalStatus == ContentApprovalStatus.Approved &&
                    lesson.Course.IsPublished)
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
                .Where(item =>
                    item.LessonId == lessonId &&
                    item.ApprovalStatus == ContentApprovalStatus.Approved &&
                    item.Course.IsPublished)
                .Select(item => new LessonReadingDto
                {
                    Status = LessonReadingStatus.Ok,
                    CourseId = item.CourseId,
                    LessonId = item.LessonId,
                    OrderNumber = item.OrderNumber,
                    Title = item.Title,
                    Content = item.Content,
                    VideoUrl = VideoUrl.ToEmbedUrl(item.VideoUrl),
                    CourseTitle = item.Course.Title
                })
                .FirstOrDefaultAsync(cancellationToken);

            if (lesson is null)
            {
                return new LessonReadingDto { Status = LessonReadingStatus.NotFound };
            }

            lesson.PreviousLessonId = await _context.Lessons
                .AsNoTracking()
                .Where(item => item.CourseId == lesson.CourseId &&
                    item.ApprovalStatus == ContentApprovalStatus.Approved &&
                    item.Course.IsPublished &&
                    item.OrderNumber < lesson.OrderNumber)
                .OrderByDescending(item => item.OrderNumber)
                .Select(item => (int?)item.LessonId)
                .FirstOrDefaultAsync(cancellationToken);
            lesson.NextLessonId = await _context.Lessons
                .AsNoTracking()
                .Where(item => item.CourseId == lesson.CourseId &&
                    item.ApprovalStatus == ContentApprovalStatus.Approved &&
                    item.Course.IsPublished &&
                    item.OrderNumber > lesson.OrderNumber)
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

        public async Task<LessonReadingDto?> GetForAdminPreviewAsync(int lessonId, CancellationToken cancellationToken = default)
        {
            return await _context.Lessons
                .AsNoTracking()
                .Where(lesson => lesson.LessonId == lessonId)
                .Select(lesson => new LessonReadingDto
                {
                    Status = LessonReadingStatus.Ok,
                    CourseId = lesson.CourseId,
                    LessonId = lesson.LessonId,
                    OrderNumber = lesson.OrderNumber,
                    Title = lesson.Title,
                    Content = lesson.Content,
                    VideoUrl = VideoUrl.ToEmbedUrl(lesson.VideoUrl),
                    CourseTitle = lesson.Course.Title
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<int> GetNextOrderNumberAsync(ActorContext actor, int courseId, CancellationToken cancellationToken = default)
        {
            var lessons = _context.Lessons
                .AsNoTracking()
                .Where(lesson => lesson.CourseId == courseId);
            if (!actor.IsAdmin)
            {
                lessons = lessons.Where(lesson => lesson.Course.InstructorId == actor.InstructorId);
            }

            var highestOrder = await lessons
                .Select(lesson => (int?)lesson.OrderNumber)
                .MaxAsync(cancellationToken);
            return (highestOrder ?? 0) + 1;
        }

        public async Task<OperationResult> CreateAsync(ActorContext actor, LessonDto dto, CancellationToken cancellationToken = default)
        {
            var instructorId = actor.IsAdmin ? null : actor.InstructorId;
            if (dto.OrderNumber < 1)
            {
                return new OperationResult(false, "يجب أن يكون رقم الترتيب 1 أو أكثر.");
            }

            if (string.IsNullOrWhiteSpace(dto.Title) || string.IsNullOrWhiteSpace(dto.Content))
            {
                return new OperationResult(false, "عنوان الدرس ومحتواه مطلوبان.");
            }

            var courseQuery = _context.Courses.Where(course => course.CourseId == dto.CourseId);
            if (instructorId is not null)
            {
                courseQuery = courseQuery.Where(course => course.InstructorId == instructorId);
            }

            if (!await courseQuery.AnyAsync(cancellationToken))
            {
                return new OperationResult(false, "الكورس غير موجود.");
            }

            var videoUrl = VideoUrl.ToEmbedUrl(dto.VideoUrl);
            if (!string.IsNullOrWhiteSpace(dto.VideoUrl) && videoUrl is null)
            {
                return new OperationResult(false, "أدخل رابط فيديو صالحًا.");
            }

            if (await OrderNumberExistsAsync(dto.CourseId, dto.OrderNumber, null, instructorId, cancellationToken))
            {
                return DuplicateOrderResult();
            }

            _context.Lessons.Add(new Lesson
            {
                CourseId = dto.CourseId,
                Title = dto.Title.Trim(),
                Content = dto.Content,
                OrderNumber = dto.OrderNumber,
                VideoUrl = videoUrl,
                IsFreePreview = dto.IsFreePreview,
                ApprovalStatus = instructorId is null ? ContentApprovalStatus.Approved : ContentApprovalStatus.PendingApproval,
                ApprovedAt = instructorId is null ? DateTime.UtcNow : null
            });

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return new OperationResult(true, null);
            }
            catch (DbUpdateException exception)
            {
                _logger.LogWarning(exception, "Lesson creation failed for course {CourseId} and order {OrderNumber}.", dto.CourseId, dto.OrderNumber);
                if (await OrderNumberExistsAsync(dto.CourseId, dto.OrderNumber, null, instructorId, cancellationToken))
                {
                    return DuplicateOrderResult();
                }

                _logger.LogError(exception, "Lesson creation failed for course {CourseId}.", dto.CourseId);
                return new OperationResult(false, "تعذر حفظ الدرس. يرجى المحاولة مرة أخرى.");
            }
        }

        public async Task<OperationResult> UpdateAsync(ActorContext actor, int id, LessonDto dto, CancellationToken cancellationToken = default)
        {
            var instructorId = actor.IsAdmin ? null : actor.InstructorId;
            var isFreePreview = actor.IsAdmin ? (bool?)null : dto.IsFreePreview;

            var lessonQuery = _context.Lessons.Where(item => item.LessonId == id);
            if (instructorId is not null)
            {
                lessonQuery = lessonQuery.Where(item => item.Course.InstructorId == instructorId);
            }

            var lesson = await lessonQuery.FirstOrDefaultAsync(cancellationToken);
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

            var videoUrl = VideoUrl.ToEmbedUrl(dto.VideoUrl);
            if (!string.IsNullOrWhiteSpace(dto.VideoUrl) && videoUrl is null)
            {
                return new OperationResult(false, "أدخل رابط فيديو صالحًا.");
            }

            if (await OrderNumberExistsAsync(lesson.CourseId, dto.OrderNumber, id, instructorId, cancellationToken))
            {
                return DuplicateOrderResult();
            }

            lesson.Title = dto.Title.Trim();
            lesson.Content = dto.Content;
            lesson.VideoUrl = videoUrl;
            lesson.OrderNumber = dto.OrderNumber;
            if (isFreePreview.HasValue)
            {
                lesson.IsFreePreview = isFreePreview.Value;
            }

            if (lesson.ApprovalStatus == ContentApprovalStatus.Approved)
            {
                lesson.ApprovalStatus = ContentApprovalStatus.PendingApproval;
                lesson.ApprovedAt = null;
                lesson.RejectionReason = null;
            }

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return new OperationResult(true, null);
            }
            catch (DbUpdateException exception)
            {
                _logger.LogWarning(exception, "Lesson update failed for lesson {LessonId} and order {OrderNumber}.", id, dto.OrderNumber);
                if (await OrderNumberExistsAsync(lesson.CourseId, dto.OrderNumber, id, instructorId, cancellationToken))
                {
                    return DuplicateOrderResult();
                }

                _logger.LogError(exception, "Lesson update failed for lesson {LessonId}.", id);
                return new OperationResult(false, "تعذر حفظ الدرس. يرجى المحاولة مرة أخرى.");
            }
        }

        public async Task<OperationResult> ApproveLessonAsync(int id, CancellationToken cancellationToken = default)
        {
            var lesson = await _context.Lessons
                .Include(item => item.Course)
                .FirstOrDefaultAsync(item => item.LessonId == id, cancellationToken);
            if (lesson is null)
            {
                return new OperationResult(false, "الدرس غير موجود.");
            }

            lesson.ApprovalStatus = ContentApprovalStatus.Approved;
            lesson.ApprovedAt = DateTime.UtcNow;
            lesson.RejectionReason = null;
            await _context.SaveChangesAsync(cancellationToken);
            await NotifyInstructorAsync(
                lesson,
                "تمت الموافقة على الدرس",
                $"تمت الموافقة على درس «{lesson.Title}».",
                cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> RejectLessonAsync(int id, string reason, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000)
            {
                return new OperationResult(false, "اكتب سببًا للرفض لا يتجاوز 1000 حرف.");
            }

            var lesson = await _context.Lessons
                .Include(item => item.Course)
                .FirstOrDefaultAsync(item => item.LessonId == id, cancellationToken);
            if (lesson is null)
            {
                return new OperationResult(false, "الدرس غير موجود.");
            }

            lesson.ApprovalStatus = ContentApprovalStatus.Rejected;
            lesson.RejectionReason = reason.Trim();
            await _context.SaveChangesAsync(cancellationToken);
            await NotifyInstructorAsync(
                lesson,
                "تم رفض الدرس",
                $"تم رفض درس «{lesson.Title}». السبب: {lesson.RejectionReason}",
                cancellationToken);
            return new OperationResult(true, null);
        }

        private async Task NotifyInstructorAsync(
            Lesson lesson,
            string title,
            string message,
            CancellationToken cancellationToken)
        {
            if (_notificationService is null || string.IsNullOrWhiteSpace(lesson.Course?.InstructorId))
            {
                return;
            }

            await _notificationService.CreateAsync(
                lesson.Course.InstructorId,
                title,
                message,
                $"/Instructor/Lessons?courseId={lesson.CourseId}",
                cancellationToken);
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

        private async Task<bool> OrderNumberExistsAsync(int courseId, int orderNumber, int? excludedLessonId, string? instructorId, CancellationToken cancellationToken)
        {
            var lessons = _context.Lessons.Where(lesson => lesson.CourseId == courseId);
            if (instructorId is not null)
            {
                lessons = lessons.Where(lesson => lesson.Course.InstructorId == instructorId);
            }

            return await lessons.AnyAsync(lesson =>
                lesson.OrderNumber == orderNumber &&
                (!excludedLessonId.HasValue || lesson.LessonId != excludedLessonId.Value), cancellationToken);
        }

        private static OperationResult DuplicateOrderResult()
        {
            return new OperationResult(false, "رقم الترتيب مستخدم بالفعل في هذا الكورس.");
        }
    }
}