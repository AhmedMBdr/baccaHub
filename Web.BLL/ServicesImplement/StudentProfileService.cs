using Microsoft.EntityFrameworkCore;
using Web.BLL.DTOs;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Context;
using Web.DAL.Entities;
using Web.DAL.Enums;

namespace Web.BLL.ServicesImplement;

public sealed class StudentProfileService : IStudentProfileService
{
    private readonly AppDbContext _context;

    public StudentProfileService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<StudentProfileDto?> GetStudentProfileAsync(
        string studentId,
        bool includeEmail,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Users
            .AsNoTracking()
            .Where(user => user.Id == studentId)
            .Where(user => _context.UserRoles.Any(userRole =>
                userRole.UserId == user.Id &&
                _context.Roles.Any(role => role.Id == userRole.RoleId && role.Name == AppRoles.Student)));

        var profile = await query
            .Select(user => new StudentProfileDto(
                user.FullName,
                user.Bio,
                includeEmail ? user.Email : null,
                user.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);
        return profile;
    }
}