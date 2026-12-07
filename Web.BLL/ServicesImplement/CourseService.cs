using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement
{
    public class CourseService : ICourseService
    {
        private const int CourseTitleMaxLength = 100;
        private const int CourseImageUrlMaxLength = 100;

        private readonly AppDbContext _context;
        private readonly ILogger<CourseService> _logger;
        private readonly INotificationService? _notificationService;

        public CourseService(
            AppDbContext context,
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

        public async Task<PagedResult<CourseDto>> SearchPublishedAsync(string? query, int? categoryId, int page, int pageSize, string? sort = null, string? priceFilter = null, CancellationToken cancellationToken = default)
        {
            (page, pageSize) = Paging.Normalize(page, pageSize);
            query = query?.Trim();
            if (query?.Length > 100)
            {
                query = query[..100];
            }

            sort = sort?.Trim().ToLowerInvariant();
            priceFilter = priceFilter?.Trim().ToLowerInvariant();

            var courses = _context.Courses.AsNoTracking().Where(course =>
                course.IsPublished && course.ApprovalStatus == ContentApprovalStatus.Approved);
            if (categoryId.HasValue)
            {
                courses = courses.Where(course => course.CategoryId == categoryId.Value);
            }

            if (priceFilter == "free")
            {
                courses = courses.Where(course => course.Price == 0m);
            }
            else if (priceFilter == "paid")
            {
                courses = courses.Where(course => course.Price > 0m);
            }

            if (!string.IsNullOrWhiteSpace(query))
            {
                var pattern = LikePattern.Contains(query.ToLowerInvariant());
                // Case-insensitivity comes from the database collation; LOWER() on the column blocks index use and forces a per-row function.
                courses = courses.Where(course =>
                    EF.Functions.Like(course.Title, pattern, "\\") ||
                    (course.Description != null && EF.Functions.Like(course.Description, pattern, "\\")) ||
                    EF.Functions.Like(course.Category.CategoryName, pattern, "\\"));
            }

            var totalCount = await courses.CountAsync(cancellationToken);
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);
            page = totalPages == 0 ? 1 : Math.Min(page, totalPages);

            var projected = ProjectCourses(courses);
            IOrderedQueryable<CourseDto> ordered = sort switch
            {
                "rating" => projected
                    .OrderByDescending(course => course.AverageRating ?? 0m)
                    .ThenByDescending(course => course.ReviewCount),
                "price_asc" => projected.OrderBy(course => course.Price),
                "price_desc" => projected.OrderByDescending(course => course.Price),
                _ => projected.OrderByDescending(course => course.CreatedAt)
            };
            // CourseId breaks ties so paging stays deterministic.
            var items = await ordered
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
                    Description = course.Description,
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
                    Description = course.Description,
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

        public async Task<CourseDto?> GetForEditAsync(ActorContext actor, int id, CancellationToken cancellationToken = default)
        {
            var courses = _context.Courses.AsNoTracking().Where(course => course.CourseId == id);
            if (!actor.IsAdmin)
            {
                courses = courses.Where(course => course.InstructorId == actor.InstructorId);
            }

            return await ProjectCourses(courses).FirstOrDefaultAsync(cancellationToken);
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

        public async Task<OperationResult> CreateAsync(ActorContext actor, CourseDto dto, CancellationToken cancellationToken = default)
        {
            var requiredInstructorId = actor.IsAdmin ? null : actor.InstructorId;
            if (ValidatePricing(dto) is { } pricingError)
            {
                return new OperationResult(false, pricingError);
            }

            if (ValidateContent(dto) is { } contentError)
            {
                return new OperationResult(false, contentError);
            }

            if (!await _context.Categories.AnyAsync(category => category.CategoryId == dto.CategoryId, cancellationToken))
            {
                return new OperationResult(false, "التصنيف المحدد غير موجود.");
            }

            _context.Courses.Add(new Course
            {
                Title = dto.Title.Trim(),
                Description = dto.Description?.Trim(),
                ImageURL = NormalizeOptionalText(dto.ImageURL),
                CategoryId = dto.CategoryId,
                InstructorId = requiredInstructorId,
                Price = dto.Price,
                DiscountPrice = dto.DiscountPrice,
                CreatedAt = DateTime.UtcNow,
                IsPublished = false,
                ApprovalStatus = ContentApprovalStatus.Draft
            });
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> UpdateAsync(ActorContext actor, int id, CourseDto dto, CancellationToken cancellationToken = default)
        {
            var requiredInstructorId = actor.IsAdmin ? null : actor.InstructorId;
            if (ValidatePricing(dto) is { } pricingError)
            {
                return new OperationResult(false, pricingError);
            }

            if (ValidateContent(dto) is { } contentError)
            {
                return new OperationResult(false, contentError);
            }

            var courseQuery = _context.Courses.Where(item => item.CourseId == id);
            if (requiredInstructorId is not null)
            {
                courseQuery = courseQuery.Where(item => item.InstructorId == requiredInstructorId);
            }

            var course = await courseQuery.FirstOrDefaultAsync(cancellationToken);
            if (course is null)
            {
                return new OperationResult(false, "الكورس غير موجود.");
            }

            if (!await _context.Categories.AnyAsync(category => category.CategoryId == dto.CategoryId, cancellationToken))
            {
                return new OperationResult(false, "التصنيف المحدد غير موجود.");
            }

            course.Title = dto.Title.Trim();
            course.Description = dto.Description?.Trim();
            course.ImageURL = NormalizeOptionalText(dto.ImageURL);
            course.CategoryId = dto.CategoryId;
            course.Price = dto.Price;
            course.DiscountPrice = dto.DiscountPrice;
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> SetPublishedAsync(ActorContext actor, int id, bool isPublished, CancellationToken cancellationToken = default)
        {
            var requiredInstructorId = actor.IsAdmin ? null : actor.InstructorId;
            var courseQuery = _context.Courses.Where(item => item.CourseId == id);
            if (requiredInstructorId is not null)
            {
                courseQuery = courseQuery.Where(item => item.InstructorId == requiredInstructorId);
            }

            var course = await courseQuery.FirstOrDefaultAsync(cancellationToken);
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

            if (await _context.Payments.AnyAsync(payment => payment.CourseId == id, cancellationToken))
            {
                return new OperationResult(false, "لا يمكن حذف كورس مرتبط بمدفوعات.");
            }

            var lessonIds = await _context.Lessons.Where(lesson => lesson.CourseId == id)
                .Select(lesson => lesson.LessonId).ToListAsync(cancellationToken);
            var enrollmentIds = await _context.Enrollments.Where(enrollment => enrollment.CourseId == id)
                .Select(enrollment => enrollment.EnrollmentId).ToListAsync(cancellationToken);
            var discussionPostIds = await _context.DiscussionPosts.Where(post => post.CourseId == id)
                .Select(p => p.DiscussionPostId).ToListAsync(cancellationToken);

            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            await _context.QuizAttempts
                .Where(attempt => enrollmentIds.Contains(attempt.EnrollmentId) || attempt.Quiz.Lesson.CourseId == id)
                .ExecuteDeleteAsync(cancellationToken);
            await _context.LessonProgresses
                .Where(progress => lessonIds.Contains(progress.LessonId) || enrollmentIds.Contains(progress.EnrollmentId))
                .ExecuteDeleteAsync(cancellationToken);
            await _context.DiscussionReplies
                .Where(reply => discussionPostIds.Contains(reply.DiscussionPostId))
                .ExecuteDeleteAsync(cancellationToken);
            await _context.DiscussionPosts
                .Where(post => post.CourseId == id)
                .ExecuteDeleteAsync(cancellationToken);
            await _context.CourseAnnouncements
                .Where(announcement => announcement.CourseId == id)
                .ExecuteDeleteAsync(cancellationToken);
            await _context.Certificates
                .Where(certificate => enrollmentIds.Contains(certificate.EnrollmentId))
                .ExecuteDeleteAsync(cancellationToken);
            await _context.Reviews
                .Where(review => review.CourseId == id)
                .ExecuteDeleteAsync(cancellationToken);
            await _context.Enrollments
                .Where(enrollment => enrollment.CourseId == id)
                .ExecuteDeleteAsync(cancellationToken);
            await _context.Lessons
                .Where(lesson => lesson.CourseId == id)
                .ExecuteDeleteAsync(cancellationToken);
            await _context.Courses
                .Where(c => c.CourseId == id)
                .ExecuteDeleteAsync(cancellationToken);
            try
            {
                await transaction.CommitAsync(cancellationToken);
                return new OperationResult(true, null);
            }
            catch (DbUpdateException exception)
            {
                await transaction.RollbackAsync(cancellationToken);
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
                Description = course.Description,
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

        private static string? ValidateContent(CourseDto dto)
        {
            var title = dto.Title?.Trim();
            if (string.IsNullOrWhiteSpace(title))
            {
                return "عنوان الكورس مطلوب.";
            }

            if (title.Length > CourseTitleMaxLength)
            {
                return $"لا يمكن أن يتجاوز عنوان الكورس {CourseTitleMaxLength} حرفًا.";
            }

            var imageUrl = NormalizeOptionalText(dto.ImageURL);
            if (imageUrl is null)
            {
                return null;
            }

            if (imageUrl.Length > CourseImageUrlMaxLength)
            {
                return $"لا يمكن أن يتجاوز رابط الصورة {CourseImageUrlMaxLength} حرفًا.";
            }

            if (imageUrl.StartsWith("//", StringComparison.Ordinal))
            {
                return "رابط الصورة غير صالح.";
            }

            if (imageUrl.StartsWith('/'))
            {
                return null;
            }

            if (Uri.TryCreate(imageUrl, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
                !string.IsNullOrEmpty(uri.Host))
            {
                return null;
            }

            return "رابط الصورة غير صالح. استخدم مسارًا داخليًا يبدأ بـ / أو رابط http/https.";
        }

        private static string? NormalizeOptionalText(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
