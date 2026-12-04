using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Web.BLL;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entites;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement;

public sealed class CertificateService : ICertificateService
{
    private sealed class CertificateLookup
    {
        public string OwnerUserId { get; set; } = string.Empty;
        public string CertificateCode { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string CourseTitle { get; set; } = string.Empty;
        public string InstructorName { get; set; } = string.Empty;
        public DateTime IssuedAt { get; set; }
    }

    private readonly EcommerceDbContext _context;
    private readonly ILogger<CertificateService> _logger;

    public CertificateService(EcommerceDbContext context, ILogger<CertificateService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<CertificateViewDto?> EnsureIssuedAsync(int enrollmentId, CancellationToken cancellationToken = default)
    {
        var enrollment = await _context.Enrollments.AsNoTracking()
            .Where(item => item.EnrollmentId == enrollmentId && item.statues == EnrollmentStatuses.Active)
            .Select(item => new
            {
                item.EnrollmentId,
                item.UserId,
                item.CourseId,
                StudentName = item.User.FullName,
                CourseTitle = item.Course.Title,
                InstructorName = item.Course.Instructor != null ? item.Course.Instructor.FullName : string.Empty
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (enrollment is null)
        {
            return null;
        }

        var existing = await _context.Certificates.AsNoTracking()
            .Where(item => item.EnrollmentId == enrollmentId)
            .Select(item => new CertificateViewDto
            {
                CertificateCode = item.CertificateCode,
                StudentName = enrollment.StudentName,
                CourseTitle = enrollment.CourseTitle,
                InstructorName = enrollment.InstructorName,
                IssuedAt = item.IssuedAt
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var approvedLessonIds = await _context.Lessons.AsNoTracking()
            .Where(lesson => lesson.CourseId == enrollment.CourseId &&
                lesson.ApprovalStatus == ContentApprovalStatus.Approved)
            .Select(lesson => lesson.LessonId)
            .ToListAsync(cancellationToken);
        if (approvedLessonIds.Count == 0)
        {
            return null;
        }

        var completedLessonIds = await _context.LessonProgresses.AsNoTracking()
            .Where(progress => progress.EnrollmentId == enrollmentId &&
                progress.IsCompleted &&
                approvedLessonIds.Contains(progress.LessonId))
            .Select(progress => progress.LessonId)
            .Distinct()
            .ToListAsync(cancellationToken);
        if (completedLessonIds.Count < approvedLessonIds.Count)
        {
            return null;
        }

        var quizIds = await _context.Quizzes.AsNoTracking()
            .Where(quiz => approvedLessonIds.Contains(quiz.LessonId))
            .Select(quiz => quiz.QuizId)
            .ToListAsync(cancellationToken);
        if (quizIds.Count > 0)
        {
            var passedQuizIds = await _context.QuizAttempts.AsNoTracking()
                .Where(attempt => attempt.EnrollmentId == enrollmentId &&
                    attempt.ScorePercent >= QuizRules.PassingPercent &&
                    quizIds.Contains(attempt.QuizId))
                .Select(attempt => attempt.QuizId)
                .Distinct()
                .ToListAsync(cancellationToken);
            if (passedQuizIds.Count < quizIds.Count)
            {
                return null;
            }
        }

        var certificateCode = $"BH-{DateTime.UtcNow.Year}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        var certificate = new Certificate
        {
            EnrollmentId = enrollmentId,
            CertificateCode = certificateCode,
            IssuedAt = DateTime.UtcNow
        };
        var notification = new Notification
        {
            UserId = enrollment.UserId,
            Title = "تم إصدار شهادة إتمام",
            Message = $"تهانينا! حصلت على شهادة إتمام كورس {enrollment.CourseTitle}.",
            LinkUrl = $"/Certificates/View/{certificateCode}",
            CreatedAt = DateTime.UtcNow
        };

        _context.Certificates.Add(certificate);
        _context.Notifications.Add(notification);
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            _context.Entry(certificate).State = EntityState.Detached;
            _context.Entry(notification).State = EntityState.Detached;
            _logger.LogWarning(exception, "Certificate could not be issued for enrollment {EnrollmentId}.", enrollmentId);
            return await GetIssuedForEnrollmentAsync(enrollmentId, cancellationToken);
        }

        return new CertificateViewDto
        {
            CertificateCode = certificate.CertificateCode,
            StudentName = enrollment.StudentName,
            CourseTitle = enrollment.CourseTitle,
            InstructorName = enrollment.InstructorName,
            IssuedAt = certificate.IssuedAt
        };
    }

    public async Task<IReadOnlyList<CertificateSummaryDto>> GetForStudentAsync(string userId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Array.Empty<CertificateSummaryDto>();
        }

        return await (
                from certificate in _context.Certificates.AsNoTracking()
                join enrollment in _context.Enrollments.AsNoTracking() on certificate.EnrollmentId equals enrollment.EnrollmentId
                join course in _context.Courses.AsNoTracking() on enrollment.CourseId equals course.CourseId
                where enrollment.UserId == userId
                orderby certificate.IssuedAt descending
                select new CertificateSummaryDto
                {
                    CertificateCode = certificate.CertificateCode,
                    CourseTitle = course.Title,
                    InstructorName = course.Instructor != null ? course.Instructor.FullName : string.Empty,
                    IssuedAt = certificate.IssuedAt
                })
            .ToListAsync(cancellationToken);
    }

    public async Task<CertificateViewDto?> GetForViewerAsync(string userId, bool isAdmin, string? code, CancellationToken cancellationToken = default)
    {
        var certificate = await QueryCertificateAsync(code, cancellationToken);
        if (certificate is null || (!isAdmin && certificate.OwnerUserId != userId))
        {
            return null;
        }

        return ToViewDto(certificate);
    }

    public async Task<CertificateViewDto?> GetByCodeAsync(string? code, CancellationToken cancellationToken = default)
    {
        var certificate = await QueryCertificateAsync(code, cancellationToken);
        return certificate is null ? null : ToViewDto(certificate);
    }

    private Task<CertificateLookup?> QueryCertificateAsync(string? code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return Task.FromResult<CertificateLookup?>(null);
        }

        var normalizedCode = code.Trim().ToUpperInvariant();
        return (
                from certificate in _context.Certificates.AsNoTracking()
                join enrollment in _context.Enrollments.AsNoTracking() on certificate.EnrollmentId equals enrollment.EnrollmentId
                join course in _context.Courses.AsNoTracking() on enrollment.CourseId equals course.CourseId
                join student in _context.Users.AsNoTracking() on enrollment.UserId equals student.Id
                where certificate.CertificateCode == normalizedCode
                select new CertificateLookup
                {
                    OwnerUserId = enrollment.UserId,
                    CertificateCode = certificate.CertificateCode,
                    StudentName = student.FullName,
                    CourseTitle = course.Title,
                    InstructorName = course.Instructor != null ? course.Instructor.FullName : string.Empty,
                    IssuedAt = certificate.IssuedAt
                })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private Task<CertificateViewDto?> GetIssuedForEnrollmentAsync(int enrollmentId, CancellationToken cancellationToken) =>
        (
            from certificate in _context.Certificates.AsNoTracking()
            join enrollment in _context.Enrollments.AsNoTracking() on certificate.EnrollmentId equals enrollment.EnrollmentId
            join course in _context.Courses.AsNoTracking() on enrollment.CourseId equals course.CourseId
            join student in _context.Users.AsNoTracking() on enrollment.UserId equals student.Id
            where certificate.EnrollmentId == enrollmentId
            select new CertificateViewDto
            {
                CertificateCode = certificate.CertificateCode,
                StudentName = student.FullName,
                CourseTitle = course.Title,
                InstructorName = course.Instructor != null ? course.Instructor.FullName : string.Empty,
                IssuedAt = certificate.IssuedAt
            })
        .FirstOrDefaultAsync(cancellationToken);

    private static CertificateViewDto ToViewDto(CertificateLookup certificate) => new()
    {
        CertificateCode = certificate.CertificateCode,
        StudentName = certificate.StudentName,
        CourseTitle = certificate.CourseTitle,
        InstructorName = certificate.InstructorName,
        IssuedAt = certificate.IssuedAt
    };
}
