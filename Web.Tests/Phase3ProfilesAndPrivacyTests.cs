using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Web.BLL;
using Web.Controllers;
using Web.DAL.Entites;
using Web.Tests.Support;
using Web.ViewModel;
using Xunit;

namespace Web.Tests;

public sealed class Phase3ProfilesAndPrivacyTests
{
    [Fact]
    public async Task Instructor_profile_shows_only_approved_published_courses_and_public_review_snippets()
    {
        using var testDb = TestDb.Create();
        var instructor = AddUser(testDb.Db, "instructor-profile", AppRoles.Instructor, "instructor@example.test", "Instructor Name");
        instructor.Bio = "Instructor bio";
        instructor.Headline = "Instructor headline";
        instructor.PortfolioUrl = "https://example.test/portfolio";
        await testDb.Db.SaveChangesAsync();

        var publishedCourse = Seed.Course(testDb.Db);
        publishedCourse.InstructorId = instructor.Id;
        var unpublishedCourse = Seed.Course(testDb.Db, published: false);
        unpublishedCourse.InstructorId = instructor.Id;
        var pendingCourse = Seed.Course(testDb.Db);
        pendingCourse.InstructorId = instructor.Id;
        pendingCourse.ApprovalStatus = Web.DAL.Enums.ContentApprovalStatus.PendingApproval;
        await testDb.Db.SaveChangesAsync();

        var reviewer = AddUser(testDb.Db, "student-reviewer", AppRoles.Student, "reviewer@example.test", "Reviewer Example");
        testDb.Db.Reviews.AddRange(
            new Review
            {
                UserId = reviewer.Id,
                CourseId = publishedCourse.CourseId,
                Rating = 4,
                Comment = "Course review",
                CreatedAt = DateTime.UtcNow
            },
            new Review
            {
                UserId = reviewer.Id,
                CourseId = unpublishedCourse.CourseId,
                Rating = 1,
                Comment = "Hidden course review",
                CreatedAt = DateTime.UtcNow
            });
        testDb.Db.InstructorReviews.Add(new InstructorReview
        {
            InstructorId = instructor.Id,
            StudentId = reviewer.Id,
            Rating = 5,
            Comment = "Instructor review",
            CreatedAt = DateTime.UtcNow
        });
        await testDb.Db.SaveChangesAsync();

        var controller = CreateController<InstructorsController>(testDb);
        var result = await controller.Profile(instructor.Id, 1, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("Profile", view.ViewName);
        var model = Assert.IsType<InstructorProfileViewModel>(view.Model);
        Assert.Equal("Instructor bio", model.Bio);
        Assert.Equal("Instructor headline", model.Headline);
        Assert.Equal("https://example.test/portfolio", model.PortfolioUrl);
        Assert.Equal(4m, model.AverageCourseRating);
        var course = Assert.Single(model.Courses);
        Assert.Equal(publishedCourse.CourseId, course.CourseId);
        var review = Assert.Single(model.InstructorReviews);
        Assert.Equal("Reviewer", review.ReviewerDisplayName);
        Assert.Equal("Instructor review", review.Comment);
        Assert.DoesNotContain(
            typeof(InstructorPublicReviewViewModel).GetProperties(),
            property => property.Name is "StudentId" or "Email" or "UserId");
    }

    [Fact]
    public async Task Student_with_active_enrollment_can_submit_and_update_one_instructor_review()
    {
        using var testDb = TestDb.Create();
        var instructor = AddUser(testDb.Db, "instructor-reviewed", AppRoles.Instructor, "instructor@example.test", "Instructor");
        var student = AddUser(testDb.Db, "student-reviewing", AppRoles.Student, "student@example.test", "Student");
        var course = Seed.Course(testDb.Db);
        course.InstructorId = instructor.Id;
        Seed.Enroll(testDb.Db, student, course);

        var controller = CreateController<InstructorsController>(testDb, student.Id, AppRoles.Student);
        var form = new InstructorReviewFormViewModel { Rating = 5, Comment = "Excellent" };
        var result = await controller.SubmitReview(instructor.Id, form, CancellationToken.None);

        Assert.IsType<RedirectToActionResult>(result);
        var savedReview = await testDb.Db.InstructorReviews.SingleAsync();
        Assert.Equal(5, savedReview.Rating);
        Assert.Equal("Excellent", savedReview.Comment);

        form = new InstructorReviewFormViewModel { Rating = 3, Comment = "Updated" };
        result = await controller.SubmitReview(instructor.Id, form, CancellationToken.None);

        Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(1, await testDb.Db.InstructorReviews.CountAsync());
        savedReview = await testDb.Db.InstructorReviews.SingleAsync();
        Assert.Equal(3, savedReview.Rating);
        Assert.Equal("Updated", savedReview.Comment);
    }

    [Fact]
    public async Task Student_without_active_enrollment_cannot_submit_an_instructor_review()
    {
        using var testDb = TestDb.Create();
        var instructor = AddUser(testDb.Db, "instructor-not-enrolled", AppRoles.Instructor, "instructor@example.test", "Instructor");
        var student = AddUser(testDb.Db, "student-not-enrolled", AppRoles.Student, "student@example.test", "Student");
        var course = Seed.Course(testDb.Db);
        course.InstructorId = instructor.Id;
        testDb.Db.Enrollments.Add(new Enrollment
        {
            UserId = student.Id,
            CourseId = course.CourseId,
            EnrollmentDate = DateTime.UtcNow,
            statues = "Inactive"
        });
        await testDb.Db.SaveChangesAsync();

        var controller = CreateController<InstructorsController>(testDb, student.Id, AppRoles.Student);
        var result = await controller.SubmitReview(
            instructor.Id,
            new InstructorReviewFormViewModel { Rating = 5, Comment = "Not eligible" },
            CancellationToken.None);

        Assert.IsType<ForbidResult>(result);
        Assert.Empty(await testDb.Db.InstructorReviews.ToListAsync());
    }

    [Fact]
    public async Task Student_cannot_view_another_students_profile()
    {
        using var testDb = TestDb.Create();
        var studentA = AddUser(testDb.Db, "student-a", AppRoles.Student, "a@example.test", "Student A");
        var studentB = AddUser(testDb.Db, "student-b", AppRoles.Student, "b@example.test", "Student B");

        var controller = CreateController<StudentsController>(testDb, studentA.Id, AppRoles.Student);
        var result = await controller.Profile(studentB.Id, CancellationToken.None);

        Assert.IsType<ForbidResult>(result);
    }

    [Fact]
    public async Task Admin_can_view_any_student_profile()
    {
        using var testDb = TestDb.Create();
        var admin = AddUser(testDb.Db, "admin-profile", AppRoles.Admin, "admin@example.test", "Admin");
        var student = AddUser(testDb.Db, "student-admin-profile", AppRoles.Student, "student@example.test", "Student");

        var controller = CreateController<StudentsController>(testDb, admin.Id, AppRoles.Admin);
        var result = await controller.Profile(student.Id, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        Assert.Equal("student@example.test", Assert.IsType<StudentProfileViewModel>(view.Model).Email);
    }

    [Fact]
    public async Task Instructor_can_view_an_enrolled_students_profile_without_email()
    {
        using var testDb = TestDb.Create();
        var instructor = AddUser(testDb.Db, "instructor-student-profile", AppRoles.Instructor, "instructor@example.test", "Instructor");
        var student = AddUser(testDb.Db, "student-enrolled-profile", AppRoles.Student, "private@example.test", "Enrolled Student");
        var course = Seed.Course(testDb.Db);
        course.InstructorId = instructor.Id;
        Seed.Enroll(testDb.Db, student, course);

        var controller = CreateController<StudentsController>(testDb, instructor.Id, AppRoles.Instructor);
        var result = await controller.Profile(student.Id, CancellationToken.None);

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<StudentProfileViewModel>(view.Model);
        Assert.Equal("Enrolled Student", model.FullName);
        Assert.Null(model.Email);
    }

    [Fact]
    public async Task Instructor_cannot_view_a_student_without_active_enrollment_in_their_course()
    {
        using var testDb = TestDb.Create();
        var instructor = AddUser(testDb.Db, "instructor-unrelated-profile", AppRoles.Instructor, "instructor@example.test", "Instructor");
        var student = AddUser(testDb.Db, "student-unrelated-profile", AppRoles.Student, "private@example.test", "Student");
        var course = Seed.Course(testDb.Db);
        course.InstructorId = instructor.Id;
        testDb.Db.Enrollments.Add(new Enrollment
        {
            UserId = student.Id,
            CourseId = course.CourseId,
            EnrollmentDate = DateTime.UtcNow,
            statues = "Inactive"
        });
        await testDb.Db.SaveChangesAsync();

        var controller = CreateController<StudentsController>(testDb, instructor.Id, AppRoles.Instructor);
        var result = await controller.Profile(student.Id, CancellationToken.None);

        Assert.IsType<ForbidResult>(result);
    }

    private static User AddUser(
        Web.DAL.Context.EcommerceDbContext db,
        string id,
        string roleName,
        string email,
        string fullName)
    {
        var role = db.Roles.SingleOrDefault(item => item.Name == roleName);
        if (role is null)
        {
            role = new IdentityRole
            {
                Id = $"role-{roleName}",
                Name = roleName,
                NormalizedName = roleName.ToUpperInvariant()
            };
            db.Roles.Add(role);
        }

        var user = new User
        {
            Id = id,
            UserName = id,
            NormalizedUserName = id.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = fullName
        };
        db.Users.Add(user);
        db.UserRoles.Add(new IdentityUserRole<string> { UserId = user.Id, RoleId = role.Id });
        db.SaveChanges();
        return user;
    }

    private static TController CreateController<TController>(
        TestDb testDb,
        string? userId = null,
        string? role = null)
        where TController : Controller
    {
        var controller = Assert.IsAssignableFrom<TController>(Activator.CreateInstance(typeof(TController), testDb.Db));
        var claims = new List<Claim>();
        if (userId is not null)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
        }
        if (role is not null)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"))
        };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new TestTempDataProvider());
        return controller;
    }

    private sealed class TestTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
