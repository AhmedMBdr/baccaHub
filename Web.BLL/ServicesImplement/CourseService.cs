using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entites;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement
{
    public class CourseService : ICourseService
    {
        private readonly EcommerceDbContext _context;
        private readonly ILogger<CourseService> _logger;
        private readonly INotificationService? _notificationService;

        public CourseService(
            EcommerceDbContext context,
            ILogger<CourseService> logger,
            INotificationService? notificationService = null)
        {
            _context = context;
            _logger = logger;
            _notificationService = notificationService;
        }

        public async Task<IReadOnlyList<CourseDto>> GetCatalogAsync(CancellationToken cancellationToken = default)
        {
            return await ProjectCourses(_context.Courses
                .AsNoTracking()
                .Where(course => course.IsPublished && course.ApprovalStatus == ContentApprovalStatus.Approved))
                .OrderBy(course => course.CourseId)
                .ToListAsync(cancellationToken);
        }

        public async Task<PagedResult<CourseDto>> SearchPublishedAsync(string? query, int? categoryId, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            (page, pageSize) = Paging.Normalize(page, pageSize);
            query = query?.Trim();
            if (query?.Length > 100)
            {
                query = query[..100];
            }

            var courses = _context.Courses.AsNoTracking().Where(course =>
                course.IsPublished && course.ApprovalStatus == ContentApprovalStatus.Approved);
            if (categoryId.HasValue)
            {
                courses = courses.Where(course => course.CategoryId == categoryId.Value);
            }

            if (!string.IsNullOrWhiteSpace(query))
            {
                var pattern = LikePattern.Contains(query.ToLowerInvariant());
                courses = courses.Where(course =>
                    EF.Functions.Like(course.Title.ToLower(), pattern, "\\") ||
                    (course.Descripation != null && EF.Functions.Like(course.Descripation.ToLower(), pattern, "\\")) ||
                    EF.Functions.Like(course.Category.CategoryName.ToLower(), pattern, "\\"));
            }

            var totalCount = await courses.CountAsync(cancellationToken);
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
            var items = await ProjectCourses(courses)
                .OrderByDescending(course => course.CreatedAt)
                .ThenByDescending(course => course.CourseId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);
            return new PagedResult<CourseDto>(items, page, pageSize, totalCount);
        }

        public async Task<CourseDetailsDto?> GetDetailsAsync(int courseId, CancellationToken cancellationToken = default)
        {
            return await _context.Courses
                .AsNoTracking()
                .Where(course => course.CourseId == courseId &&
                    course.IsPublished &&
                    course.ApprovalStatus == ContentApprovalStatus.Approved)
                .Select(course => new CourseDetailsDto
                {
                    CourseId = course.CourseId,
                    Title = course.Title,
                    Descripation = course.Descripation,
                    CategoryName = course.Category.CategoryName,
                    Price = course.Price,
                    DiscountPrice = course.DiscountPrice,
                    InstructorId = course.InstructorId,
                    InstructorName = course.Instructor != null ? course.Instructor.FullName : null,
                    InstructorAverageRating = course.InstructorId == null
                        ? null
                        : course.Instructor!.ReceivedInstructorReviews
                            .Select(review => (decimal?)review.Rating)
                            .Average(),
                    InstructorReviewCount = course.InstructorId == null
                        ? 0
                        : course.Instructor!.ReceivedInstructorReviews.Count(),
                    Lessons = course.Lessons
                        .Where(lesson => lesson.ApprovalStatus == ContentApprovalStatus.Approved)
                        .OrderBy(lesson => lesson.OrderNumber)
                        .Select(lesson => new CourseLessonDto
                        {
                            LessonId = lesson.LessonId,
                            Title = lesson.Title,
                            OrderNumber = lesson.OrderNumber
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<CourseDetailsDto?> GetForAdminPreviewAsync(int courseId, CancellationToken cancellationToken = default)
        {
            return await _context.Courses
                .AsNoTracking()
                .Where(course => course.CourseId == courseId)
                .Select(course => new CourseDetailsDto
                {
                    CourseId = course.CourseId,
                    Title = course.Title,
                    Descripation = course.Descripation,
                    CategoryName = course.Category.CategoryName,
                    Lessons = course.Lessons
                        .OrderBy(lesson => lesson.OrderNumber)
                        .Select(lesson => new CourseLessonDto
                        {
                            LessonId = lesson.LessonId,
                            Title = lesson.Title,
                            OrderNumber = lesson.OrderNumber
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<PagedResult<CourseDto>> GetAllForAdminAsync(int page, int pageSize, CancellationToken cancellationToken = default)
        {
            (page, pageSize) = Paging.Normalize(page, pageSize);
            var courses = _context.Courses.AsNoTracking();
            var totalCount = await courses.CountAsync(cancellationToken);
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
            var items = await ProjectCourses(courses)
                .OrderByDescending(course => course.CourseId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);
            return new PagedResult<CourseDto>(items, page, pageSize, totalCount);
        }

        public async Task<CourseDto?> GetForEditAsync(int id, CancellationToken cancellationToken = default)
        {
            return await ProjectCourses(_context.Courses.AsNoTracking().Where(course => course.CourseId == id))
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<PagedResult<CourseDto>> GetForInstructorAsync(string instructorId, int page, int pageSize, CancellationToken cancellationToken = default)
        {
            (page, pageSize) = Paging.Normalize(page, pageSize);
            var courses = _context.Courses.AsNoTracking().Where(course => course.InstructorId == instructorId);
            var totalCount = await courses.CountAsync(cancellationToken);
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            page = totalPages == 0 ? 1 : Math.Min(page, totalPages);
            var items = await ProjectCourses(courses)
                .OrderByDescending(course => course.CreatedAt)
                .ThenByDescending(course => course.CourseId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);
            return new PagedResult<CourseDto>(items, page, pageSize, totalCount);
        }

        public async Task<CourseDto?> GetForInstructorEditAsync(string instructorId, int id, CancellationToken cancellationToken = default)
        {
            return await ProjectCourses(_context.Courses.AsNoTracking()
                    .Where(course => course.CourseId == id && course.InstructorId == instructorId))
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<OperationResult> CreateAsync(CourseDto dto, CancellationToken cancellationToken = default)
        {
            if (ValidatePricing(dto) is { } pricingError)
            {
                return new OperationResult(false, pricingError);
            }

            if (!await _context.Categories.AnyAsync(category => category.CategoryId == dto.CategoryId, cancellationToken))
            {
                return new OperationResult(false, "التصنيف المحدد غير موجود.");
            }

            _context.Courses.Add(new Course
            {
                Title = dto.Title.Trim(),
                Descripation = dto.Descripation?.Trim(),
                ImageURL = NormalizeOptionalText(dto.ImageURL),
                CategoryId = dto.CategoryId,
                Price = dto.Price,
                DiscountPrice = dto.DiscountPrice,
                CreatedAt = DateTime.UtcNow,
                IsPublished = false,
                ApprovalStatus = ContentApprovalStatus.Draft
            });
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> CreateForInstructorAsync(string instructorId, CourseDto dto, CancellationToken cancellationToken = default)
        {
            if (ValidatePricing(dto) is { } pricingError)
            {
                return new OperationResult(false, pricingError);
            }

            if (!await _context.Categories.AnyAsync(category => category.CategoryId == dto.CategoryId, cancellationToken))
            {
                return new OperationResult(false, "التصنيف المحدد غير موجود.");
            }

            _context.Courses.Add(new Course
            {
                Title = dto.Title.Trim(),
                Descripation = dto.Descripation?.Trim(),
                ImageURL = NormalizeOptionalText(dto.ImageURL),
                CategoryId = dto.CategoryId,
                InstructorId = instructorId,
                Price = dto.Price,
                DiscountPrice = dto.DiscountPrice,
                CreatedAt = DateTime.UtcNow,
                IsPublished = false,
                ApprovalStatus = ContentApprovalStatus.Draft
            });
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> UpdateAsync(int id, CourseDto dto, CancellationToken cancellationToken = default)
        {
            if (ValidatePricing(dto) is { } pricingError)
            {
                return new OperationResult(false, pricingError);
            }

            var course = await _context.Courses.FirstOrDefaultAsync(item => item.CourseId == id, cancellationToken);
            if (course is null)
            {
                return new OperationResult(false, "الكورس غير موجود.");
            }

            if (!await _context.Categories.AnyAsync(category => category.CategoryId == dto.CategoryId, cancellationToken))
            {
                return new OperationResult(false, "التصنيف المحدد غير موجود.");
            }

            course.Title = dto.Title.Trim();
            course.Descripation = dto.Descripation?.Trim();
            course.ImageURL = NormalizeOptionalText(dto.ImageURL);
            course.CategoryId = dto.CategoryId;
            course.Price = dto.Price;
            course.DiscountPrice = dto.DiscountPrice;
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> UpdateForInstructorAsync(string instructorId, int id, CourseDto dto, CancellationToken cancellationToken = default)
        {
            if (ValidatePricing(dto) is { } pricingError)
            {
                return new OperationResult(false, pricingError);
            }

            var course = await _context.Courses.FirstOrDefaultAsync(
                item => item.CourseId == id && item.InstructorId == instructorId,
                cancellationToken);
            if (course is null)
            {
                return new OperationResult(false, "الكورس غير موجود.");
            }

            if (!await _context.Categories.AnyAsync(category => category.CategoryId == dto.CategoryId, cancellationToken))
            {
                return new OperationResult(false, "التصنيف المحدد غير موجود.");
            }

            course.Title = dto.Title.Trim();
            course.Descripation = dto.Descripation?.Trim();
            course.ImageURL = NormalizeOptionalText(dto.ImageURL);
            course.CategoryId = dto.CategoryId;
            course.Price = dto.Price;
            course.DiscountPrice = dto.DiscountPrice;
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> SetPublishedAsync(int id, bool isPublished, CancellationToken cancellationToken = default)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(item => item.CourseId == id, cancellationToken);
            if (course is null)
            {
                return new OperationResult(false, "الكورس غير موجود.");
            }

            if (isPublished && course.ApprovalStatus != ContentApprovalStatus.Approved)
            {
                return new OperationResult(false, "لا يمكن نشر كورس غير معتمد.");
            }

            course.IsPublished = isPublished;
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> SetPublishedForInstructorAsync(string instructorId, int id, bool isPublished, CancellationToken cancellationToken = default)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(
                item => item.CourseId == id && item.InstructorId == instructorId,
                cancellationToken);
            if (course is null)
            {
                return new OperationResult(false, "الكورس غير موجود.");
            }

            if (isPublished && course.ApprovalStatus != ContentApprovalStatus.Approved)
            {
                return new OperationResult(false, "لا يمكن نشر كورس غير معتمد.");
            }

            course.IsPublished = isPublished;
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> ApproveCourseAsync(int id, CancellationToken cancellationToken = default)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(item => item.CourseId == id, cancellationToken);
            if (course is null)
            {
                return new OperationResult(false, "الكورس غير موجود.");
            }

            var now = DateTime.UtcNow;
            course.ApprovalStatus = ContentApprovalStatus.Approved;
            course.ApprovedAt = now;
            course.RejectionReason = null;

            var lessons = await _context.Lessons
                .Where(lesson => lesson.CourseId == id &&
                    (lesson.ApprovalStatus == ContentApprovalStatus.Draft ||
                     lesson.ApprovalStatus == ContentApprovalStatus.PendingApproval))
                .ToListAsync(cancellationToken);
            foreach (var lesson in lessons)
            {
                lesson.ApprovalStatus = ContentApprovalStatus.Approved;
                lesson.ApprovedAt = now;
                lesson.RejectionReason = null;
            }

            await _context.SaveChangesAsync(cancellationToken);
            await NotifyInstructorAsync(
                course,
                "تمت الموافقة على الكورس",
                $"تمت الموافقة على كورس «{course.Title}» وأصبح متاحًا للطلاب.",
                cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> UnapproveCourseAsync(int id, CancellationToken cancellationToken = default)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(item => item.CourseId == id, cancellationToken);
            if (course is null)
            {
                return new OperationResult(false, "الكورس غير موجود.");
            }

            course.ApprovalStatus = ContentApprovalStatus.PendingApproval;
            course.ApprovedAt = null;
            course.IsPublished = false;
            await _context.SaveChangesAsync(cancellationToken);
            await NotifyInstructorAsync(
                course,
                "تم إلغاء اعتماد الكورس",
                $"تم إلغاء اعتماد كورس «{course.Title}» وهو الآن قيد المراجعة.",
                cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> RejectCourseAsync(int id, string reason, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000)
            {
                return new OperationResult(false, "اكتب سببًا للرفض لا يتجاوز 1000 حرف.");
            }

            var course = await _context.Courses.FirstOrDefaultAsync(item => item.CourseId == id, cancellationToken);
            if (course is null)
            {
                return new OperationResult(false, "الكورس غير موجود.");
            }

            course.ApprovalStatus = ContentApprovalStatus.Rejected;
            course.RejectionReason = reason.Trim();
            course.IsPublished = false;
            await _context.SaveChangesAsync(cancellationToken);
            await NotifyInstructorAsync(
                course,
                "تم رفض الكورس",
                $"تم رفض كورس «{course.Title}». السبب: {course.RejectionReason}",
                cancellationToken);
            return new OperationResult(true, null);
        }

        private async Task NotifyInstructorAsync(
            Course course,
            string title,
            string message,
            CancellationToken cancellationToken)
        {
            if (_notificationService is null || string.IsNullOrWhiteSpace(course.InstructorId))
            {
                return;
            }

            await _notificationService.CreateAsync(
                course.InstructorId,
                title,
                message,
                $"/Instructor/Courses/Edit/{course.CourseId}",
                cancellationToken);
        }

        public async Task<OperationResult> DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var course = await _context.Courses.FirstOrDefaultAsync(item => item.CourseId == id, cancellationToken);
            if (course is null)
            {
                return new OperationResult(false, "الكورس غير موجود.");
            }

            var lessonIds = await _context.Lessons.Where(lesson => lesson.CourseId == id)
                .Select(lesson => lesson.LessonId).ToListAsync(cancellationToken);
            var enrollmentIds = await _context.Enrollments.Where(enrollment => enrollment.CourseId == id)
                .Select(enrollment => enrollment.EnrollmentId).ToListAsync(cancellationToken);

            var attempts = await _context.QuizAttempts.Where(attempt =>
                enrollmentIds.Contains(attempt.EnrollmentId) || attempt.Quiz.Lesson.CourseId == id).ToListAsync(cancellationToken);
            var progress = await _context.LessonProgresses.Where(item =>
                lessonIds.Contains(item.LessonId) || enrollmentIds.Contains(item.EnrollmentId)).ToListAsync(cancellationToken);
            var reviews = await _context.Reviews.Where(review => review.CourseId == id).ToListAsync(cancellationToken);
            var enrollments = await _context.Enrollments.Where(enrollment => enrollment.CourseId == id).ToListAsync(cancellationToken);
            var lessons = await _context.Lessons.Where(lesson => lesson.CourseId == id).ToListAsync(cancellationToken);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            _context.QuizAttempts.RemoveRange(attempts);
            _context.LessonProgresses.RemoveRange(progress);
            _context.Reviews.RemoveRange(reviews);
            _context.Enrollments.RemoveRange(enrollments);
            _context.Lessons.RemoveRange(lessons);
            _context.Courses.Remove(course);
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return new OperationResult(true, null);
            }
            catch (DbUpdateException exception)
            {
                _logger.LogError(exception, "Deleting course {CourseId} and its related records failed.", id);
                return new OperationResult(false, "تعذر حذف الكورس وبياناته المرتبطة. حاول مرة أخرى.");
            }
        }

        private static IQueryable<CourseDto> ProjectCourses(IQueryable<Course> courses)
        {
            return courses.Select(course => new CourseDto
            {
                CourseId = course.CourseId,
                Title = course.Title,
                Descripation = course.Descripation,
                ImageURL = course.ImageURL,
                CategoryId = course.CategoryId,
                CategoryName = course.Category.CategoryName,
                LessonCount = course.Lessons.Count(),
                AverageRating = course.Reviews
                    .Where(review => review.Course.IsPublished && review.Course.ApprovalStatus == ContentApprovalStatus.Approved)
                    .Select(review => (decimal?)review.Rating)
                    .Average(),
                ReviewCount = course.Reviews.Count(review =>
                    review.Course.IsPublished && review.Course.ApprovalStatus == ContentApprovalStatus.Approved),
                Price = course.Price,
                DiscountPrice = course.DiscountPrice,
                CreatedAt = course.CreatedAt,
                IsPublished = course.IsPublished,
                ApprovalStatus = course.ApprovalStatus,
                RejectionReason = course.RejectionReason
            });
        }

        private static string? ValidatePricing(CourseDto dto)
        {
            if (dto.Price < 0m)
            {
                return "لا يمكن أن يكون سعر الكورس سالبًا.";
            }

            if (dto.DiscountPrice is <= 0m)
            {
                return "لا يمكن أن يكون سعر الخصم صفرًا أو سالبًا. اتركه فارغًا إذا لم يوجد خصم.";
            }

            if (dto.DiscountPrice is decimal discount && discount >= dto.Price)
            {
                return "يجب أن يكون سعر الخصم أقل من السعر الأصلي.";
            }

            return null;
        }

        private static string? NormalizeOptionalText(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
