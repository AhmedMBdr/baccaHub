using Microsoft.EntityFrameworkCore;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entities;

namespace Web.BLL.ServicesImplement;

public sealed class CourseAnnouncementService : ICourseAnnouncementService
{
    private readonly AppDbContext _context;

    public CourseAnnouncementService(AppDbContext context) => _context = context;

    public async Task<IReadOnlyList<CourseAnnouncementDto>> GetForInstructorAsync(string instructorId, int courseId, CancellationToken cancellationToken = default)
    {
        return await _context.CourseAnnouncements.AsNoTracking()
            .Where(item => item.CourseId == courseId &&
                item.InstructorId == instructorId &&
                _context.Courses.Any(course => course.CourseId == item.CourseId && course.InstructorId == instructorId))
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.CourseAnnouncementId)
            .Select(ProjectAnnouncement())
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CourseAnnouncementDto>> GetPublishedForCourseAsync(int courseId, CancellationToken cancellationToken = default)
    {
        return await _context.CourseAnnouncements.AsNoTracking()
            .Where(item => item.CourseId == courseId &&
                _context.Courses.Any(course =>
                    course.CourseId == item.CourseId &&
                    course.IsPublished &&
                    course.ApprovalStatus == Web.DAL.Enums.ContentApprovalStatus.Approved))
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.CourseAnnouncementId)
            .Select(ProjectAnnouncement())
            .ToListAsync(cancellationToken);
    }

    public async Task<CourseAnnouncementDto?> GetForInstructorEditAsync(string instructorId, int id, CancellationToken cancellationToken = default)
    {
        return await _context.CourseAnnouncements.AsNoTracking()
            .Where(item => item.CourseAnnouncementId == id &&
                item.InstructorId == instructorId &&
                _context.Courses.Any(course => course.CourseId == item.CourseId && course.InstructorId == instructorId))
            .Select(ProjectAnnouncement())
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<OperationResult> CreateForInstructorAsync(string instructorId, int courseId, string title, string body, CancellationToken cancellationToken = default)
    {
        if (!IsValid(title, body))
        {
            return InvalidAnnouncement();
        }

        if (!await _context.Courses.AnyAsync(
                course => course.CourseId == courseId && course.InstructorId == instructorId,
                cancellationToken))
        {
            return new OperationResult(false, "الكورس غير موجود.");
        }

        _context.CourseAnnouncements.Add(new CourseAnnouncement
        {
            CourseId = courseId,
            InstructorId = instructorId,
            Title = title.Trim(),
            Body = body.Trim(),
            CreatedAt = DateTime.UtcNow
        });
        await _context.SaveChangesAsync(cancellationToken);
        return new OperationResult(true, null);
    }

    public async Task<OperationResult> UpdateForInstructorAsync(string instructorId, int id, string title, string body, CancellationToken cancellationToken = default)
    {
        if (!IsValid(title, body))
        {
            return InvalidAnnouncement();
        }

        var announcement = await _context.CourseAnnouncements.FirstOrDefaultAsync(
            item => item.CourseAnnouncementId == id &&
                item.InstructorId == instructorId &&
                _context.Courses.Any(course => course.CourseId == item.CourseId && course.InstructorId == instructorId),
            cancellationToken);
        if (announcement is null)
        {
            return new OperationResult(false, "الإعلان غير موجود.");
        }

        announcement.Title = title.Trim();
        announcement.Body = body.Trim();
        await _context.SaveChangesAsync(cancellationToken);
        return new OperationResult(true, null);
    }

    public async Task<OperationResult> DeleteForInstructorAsync(string instructorId, int id, CancellationToken cancellationToken = default)
    {
        var announcement = await _context.CourseAnnouncements.FirstOrDefaultAsync(
            item => item.CourseAnnouncementId == id &&
                item.InstructorId == instructorId &&
                _context.Courses.Any(course => course.CourseId == item.CourseId && course.InstructorId == instructorId),
            cancellationToken);
        if (announcement is null)
        {
            return new OperationResult(false, "الإعلان غير موجود.");
        }

        _context.CourseAnnouncements.Remove(announcement);
        await _context.SaveChangesAsync(cancellationToken);
        return new OperationResult(true, null);
    }

    private static bool IsValid(string title, string body) =>
        !string.IsNullOrWhiteSpace(title) && title.Trim().Length <= 200 &&
        !string.IsNullOrWhiteSpace(body) && body.Trim().Length <= 8000;

    private static OperationResult InvalidAnnouncement() =>
        new(false, "عنوان الإعلان ومحتواه مطلوبان، مع عنوان لا يتجاوز 200 حرف ومحتوى لا يتجاوز 8000 حرف.");

    private static System.Linq.Expressions.Expression<Func<CourseAnnouncement, CourseAnnouncementDto>> ProjectAnnouncement() =>
        item => new CourseAnnouncementDto
        {
            CourseAnnouncementId = item.CourseAnnouncementId,
            CourseId = item.CourseId,
            Title = item.Title,
            Body = item.Body,
            CreatedAt = item.CreatedAt
        };
}
