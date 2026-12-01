using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entites;

namespace Web.BLL.ServicesImplement
{
    public class CourseService : ICourseService
    {
        private readonly EcommerceDbContext _context;
        private readonly ILogger<CourseService> _logger;

        public CourseService(EcommerceDbContext context, ILogger<CourseService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IReadOnlyList<CourseDto>> GetCatalogAsync(CancellationToken cancellationToken = default)
        {
            return await ProjectCourses(_context.Courses
                .AsNoTracking()
                .Where(course => course.IsPublished))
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

            var courses = _context.Courses.AsNoTracking().Where(course => course.IsPublished);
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
                .Where(course => course.CourseId == courseId && course.IsPublished)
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

        public async Task<OperationResult> CreateAsync(CourseDto dto, CancellationToken cancellationToken = default)
        {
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
                CreatedAt = DateTime.UtcNow,
                IsPublished = false
            });
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
        }

        public async Task<OperationResult> UpdateAsync(int id, CourseDto dto, CancellationToken cancellationToken = default)
        {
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

            course.IsPublished = isPublished;
            await _context.SaveChangesAsync(cancellationToken);
            return new OperationResult(true, null);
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
                AverageRating = course.Reviews.Where(review => review.Course.IsPublished).Select(review => (decimal?)review.Rating).Average(),
                ReviewCount = course.Reviews.Count(review => review.Course.IsPublished),
                CreatedAt = course.CreatedAt,
                IsPublished = course.IsPublished
            });
        }

        private static string? NormalizeOptionalText(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
