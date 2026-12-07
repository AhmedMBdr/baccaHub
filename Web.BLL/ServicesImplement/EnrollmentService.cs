using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.BLL;
using Web.DAL.Context;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement
{
    public class EnrollmentService : IEnrollmentService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<EnrollmentService> _logger;

        public EnrollmentService(AppDbContext context, ILogger<EnrollmentService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> IsEnrolledAsync(string userId, int courseId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return false;
            }

            return await _context.Enrollments
                .AsNoTracking()
                .AnyAsync(enrollment =>
                    enrollment.UserId == userId &&
                    enrollment.CourseId == courseId &&
                    enrollment.statues == EnrollmentStatuses.Active, cancellationToken);
        }

        public async Task<OperationResult> EnrollAsync(string userId, int courseId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return new OperationResult(false, "تعذر تحديد حساب الطالب.");
            }

            var course = await _context.Courses
                .AsNoTracking()
                .Where(course => course.CourseId == courseId)
                .Select(course => new { course.IsPublished, course.ApprovalStatus, course.Price })
                .SingleOrDefaultAsync(cancellationToken);
            if (course is null || !course.IsPublished || course.ApprovalStatus != ContentApprovalStatus.Approved)
            {
                return new OperationResult(false, "الكورس غير متاح.", OperationErrorCode.CourseUnavailable);
            }

            if (await IsEnrolledAsync(userId, courseId, cancellationToken))
            {
                return new OperationResult(true, null);
            }

            if (course.Price > 0 &&
                !await _context.Payments.AsNoTracking().AnyAsync(payment =>
                    payment.UserId == userId &&
                    payment.CourseId == courseId &&
                    payment.Status == PaymentStatuses.Completed, cancellationToken))
            {
                return new OperationResult(false, "يجب إتمام الدفع قبل الاشتراك في هذا الكورس.");
            }

            _context.Enrollments.Add(new Enrollment
            {
                UserId = userId,
                CourseId = courseId,
                EnrollmentDate = DateTime.UtcNow,
                statues = EnrollmentStatuses.Active
            });

            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return new OperationResult(true, null);
            }
            catch (DbUpdateException exception)
            {
                if (await IsEnrolledAsync(userId, courseId, cancellationToken))
                {
                    return new OperationResult(true, null);
                }

                _logger.LogError(exception, "Enrollment failed for user {UserId} and course {CourseId}.", userId, courseId);
                return new OperationResult(false, "تعذر الاشتراك في الكورس الآن. حاول مرة أخرى.");
            }
        }

        public async Task<bool> HasActiveEnrollmentWithInstructorAsync(string studentId, string instructorId, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(studentId) || string.IsNullOrWhiteSpace(instructorId))
            {
                return false;
            }

            return await _context.Enrollments
                .AsNoTracking()
                .AnyAsync(enrollment =>
                    enrollment.UserId == studentId &&
                    enrollment.statues == EnrollmentStatuses.Active &&
                    enrollment.Course.InstructorId == instructorId, cancellationToken);
        }
    }
}