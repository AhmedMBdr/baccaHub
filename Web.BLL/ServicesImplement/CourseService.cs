using Microsoft.EntityFrameworkCore;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entites;

namespace Web.BLL.ServicesImplement
{
    public class CourseService : ICourseService
    {
        private readonly EcommerceDbContext _context;

        public CourseService(EcommerceDbContext context)
        {
            _context = context;
        }

        public async Task<IReadOnlyList<CourseDto>> GetCatalogAsync(CancellationToken cancellationToken = default)
        {
            return await ProjectCourses(_context.Courses
                .AsNoTracking()
                .Where(course => course.IsPublished))
                .OrderBy(course => course.CourseId)
                .ToListAsync(cancellationToken);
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

        public async Task<IReadOnlyList<CourseDto>> GetAllForAdminAsync(CancellationToken cancellationToken = default)
        {
            return await ProjectCourses(_context.Courses.AsNoTracking())
                .OrderBy(course => course.CourseId)
                .ToListAsync(cancellationToken);
        }

        public async Task<CourseDto?> GetForEditAsync(int id, CancellationToken cancellationToken = default)
        {
            return await ProjectCourses(_context.Courses.AsNoTracking().Where(course => course.CourseId == id))
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<OperationResult> CreateAsync(CourseDto dto, string instructorId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(instructorId))
            {
                return new OperationResult(false, "تعذر تحديد حساب المدير الحالي.");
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
                CreatedAt = DateTime.UtcNow,
                price = 0m,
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

            var hasLessons = await _context.Lessons.AnyAsync(lesson => lesson.CourseId == id, cancellationToken);
            var hasEnrollments = await _context.Enrollments.AnyAsync(enrollment => enrollment.CourseId == id, cancellationToken);
            var hasReviews = await _context.Reviews.AnyAsync(review => review.CourseId == id, cancellationToken);
            var hasPayments = await _context.Payments.AnyAsync(payment => payment.CourseId == id, cancellationToken);
            if (hasLessons || hasEnrollments || hasReviews || hasPayments)
            {
                return new OperationResult(false, "لا يمكن حذف كورس مرتبط بدروس أو سجلات؛ يمكنك إلغاء نشره لإخفائه.");
            }

            _context.Courses.Remove(course);
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return new OperationResult(true, null);
            }
            catch (DbUpdateException)
            {
                return new OperationResult(false, "لا يمكن حذف كورس مرتبط بسجلات؛ يمكنك إلغاء نشره لإخفائه.");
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
                IsPublished = course.IsPublished
            });
        }

        private static string? NormalizeOptionalText(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
