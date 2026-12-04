using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Web.BLL;
using Web.DAL.Context;
using Web.ViewModel;

namespace Web.Controllers;

[Authorize]
public sealed class StudentsController : Controller
{
    private readonly EcommerceDbContext _db;

    public StudentsController(EcommerceDbContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Profile(string id, CancellationToken cancellationToken)
    {
        var isAdmin = User.IsInRole(AppRoles.Admin);
        if (!isAdmin)
        {
            if (!User.IsInRole(AppRoles.Instructor))
                return Forbid();

            var instructorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(instructorId))
                return Forbid();

            var hasActiveEnrollment = await _db.Enrollments
                .AsNoTracking()
                .AnyAsync(enrollment =>
                    enrollment.UserId == id &&
                    enrollment.statues == EnrollmentStatuses.Active &&
                    enrollment.Course.InstructorId == instructorId,
                    cancellationToken);
            if (!hasActiveEnrollment)
                return Forbid();
        }

        var student = await _db.Users
            .AsNoTracking()
            .Where(user => user.Id == id)
            .Where(user => _db.UserRoles.Any(userRole =>
                userRole.UserId == user.Id &&
                _db.Roles.Any(role => role.Id == userRole.RoleId && role.Name == AppRoles.Student)))
            .Select(user => new StudentProfileViewModel
            {
                FullName = user.FullName,
                Bio = user.Bio,
                Email = isAdmin ? user.Email : null,
                CreatedAt = user.CreatedAt
            })
            .SingleOrDefaultAsync(cancellationToken);

        return student is null ? NotFound() : View("Profile", student);
    }
}
