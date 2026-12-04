using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL.ServicesImplement;
using Web.DAL.Entites;
using Web.Tests.Support;
using Xunit;

// Phase 4 checkout entry: the public details page needs the paid price to route students to checkout.

namespace Web.Tests;

public sealed class Phase4EnrollmentPaymentTests
{
    [Fact]
    public async Task Paid_course_enrollment_requires_a_completed_payment()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        course.Price = 250m;
        await db.SaveChangesAsync();
        var student = Seed.Student(db);
        var service = new EnrollmentService(db, NullLogger<EnrollmentService>.Instance);

        var withoutPayment = await service.EnrollAsync(student.Id, course.CourseId);
        Assert.False(withoutPayment.Succeeded);
        Assert.False(await db.Enrollments.AnyAsync());

        db.Payments.Add(new Payment
        {
            UserId = student.Id,
            CourseId = course.CourseId,
            Amount = 250m,
            PaymentMethod = "Card",
            Status = "PendingVerification",
            PaymentDate = DateTime.UtcNow,
            OriginalCoursePrice = 250m
        });
        await db.SaveChangesAsync();

        var pendingPayment = await service.EnrollAsync(student.Id, course.CourseId);
        Assert.False(pendingPayment.Succeeded);
        Assert.False(await db.Enrollments.AnyAsync());

        var payment = await db.Payments.SingleAsync();
        payment.Status = "Completed";
        await db.SaveChangesAsync();

        var completedPayment = await service.EnrollAsync(student.Id, course.CourseId);
        Assert.True(completedPayment.Succeeded);
        Assert.True(await db.Enrollments.AnyAsync());
    }

    [Fact]
    public async Task Course_details_expose_the_paid_price_for_checkout_entry()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        course.Price = 300m;
        course.DiscountPrice = 250m;
        await db.SaveChangesAsync();
        var service = new CourseService(db, NullLogger<CourseService>.Instance);

        var details = await service.GetDetailsAsync(course.CourseId);

        Assert.NotNull(details);
        Assert.True(details!.IsPaid);
        Assert.Equal(300m, details.Price);
        Assert.Equal(250m, details.EffectivePrice);
    }

    [Fact]
    public async Task Free_course_enrollment_does_not_require_a_payment()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        var student = Seed.Student(db);
        var service = new EnrollmentService(db, NullLogger<EnrollmentService>.Instance);

        var result = await service.EnrollAsync(student.Id, course.CourseId);

        Assert.True(result.Succeeded);
        Assert.True(await db.Enrollments.AnyAsync());
    }
}
