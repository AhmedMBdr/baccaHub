using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL;
using Web.BLL.DTOs;
using Web.BLL.ServicesImplement;
using Web.DAL.Entites;
using Web.DAL.Context;
using Web.Tests.Support;
using Web.ViewModel.Payments;
using Xunit;

namespace Web.Tests;

public sealed class Phase4PaymentServiceTests
{
    [Fact]
    public void Student_payment_models_do_not_expose_platform_fee_breakdown()
    {
        var sensitiveProperties = new[]
        {
            "PlatformFeePercentage",
            "PlatformFeeAmount",
            "InstructorNetAmount"
        };
        var studentModelProperties = typeof(CourseCheckoutDto).GetProperties()
            .Concat(typeof(PaymentSimulationViewModel).GetProperties())
            .Concat(typeof(InstaPayPaymentViewModel).GetProperties())
            .Select(property => property.Name);

        Assert.DoesNotContain(studentModelProperties, property => sensitiveProperties.Contains(property));
    }

    [Fact]
    public async Task Simulated_card_payment_records_commission_and_enrolls_the_student()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var instructor = CreateUser(db);
        var student = CreateUser(db);
        var course = Seed.Course(db);
        course.Price = 200m;
        course.InstructorId = instructor.Id;
        await db.SaveChangesAsync();
        var enrollmentService = new EnrollmentService(db, NullLogger<EnrollmentService>.Instance);
        var service = new PaymentService(db, enrollmentService, NullLogger<PaymentService>.Instance);

        var result = await service.CompleteSimulatedPaymentAsync(
            student.Id, course.CourseId, PaymentMethods.BankCard, null);

        Assert.True(result.Succeeded);
        var payment = await db.Payments.SingleAsync();
        Assert.Equal("Completed", payment.Status);
        Assert.Equal(30m, payment.PlatformFeeAmount);
        Assert.Equal(170m, payment.InstructorNetAmount);
        Assert.True(await db.Enrollments.AnyAsync(enrollment =>
            enrollment.UserId == student.Id && enrollment.CourseId == course.CourseId));
    }

    [Fact]
    public async Task InstaPay_payment_stays_pending_until_an_admin_approves_it()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var instructor = CreateUser(db);
        var student = CreateUser(db);
        var course = Seed.Course(db);
        course.Price = 200m;
        course.InstructorId = instructor.Id;
        await db.SaveChangesAsync();
        var enrollmentService = new EnrollmentService(db, NullLogger<EnrollmentService>.Instance);
        var service = new PaymentService(db, enrollmentService, NullLogger<PaymentService>.Instance);

        var invalidReceipt = await service.SubmitInstaPayPaymentAsync(
            student.Id, course.CourseId, null, "REF-INVALID", "App_Data/PaymentProofs/../private.png");
        Assert.False(invalidReceipt.Succeeded);
        Assert.False(await db.Payments.AnyAsync());

        var submitted = await service.SubmitInstaPayPaymentAsync(
            student.Id, course.CourseId, null, "REF-123", "App_Data/PaymentProofs/test.png");

        Assert.True(submitted.Succeeded);
        var payment = await db.Payments.SingleAsync();
        Assert.Equal("PendingVerification", payment.Status);
        Assert.False(await db.Enrollments.AnyAsync());

        var approved = await service.ReviewInstaPayAsync("admin-id", payment.PaymentId, true, null);

        Assert.True(approved.Succeeded);
        Assert.Equal("Completed", payment.Status);
        Assert.True(await db.Enrollments.AnyAsync());
    }

    [Fact]
    public async Task Coupon_discount_and_single_use_limit_are_applied_to_the_payment()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var instructor = CreateUser(db);
        var student = CreateUser(db);
        var secondStudent = CreateUser(db);
        var course = Seed.Course(db);
        course.Price = 200m;
        course.InstructorId = instructor.Id;
        db.Coupons.Add(new Coupon
        {
            Code = "SAVE10",
            DiscountPercentage = 10m,
            CourseId = course.CourseId,
            CreatedByUserId = instructor.Id,
            MaxUses = 1,
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            IsActive = true
        });
        await db.SaveChangesAsync();
        var service = new PaymentService(
            db, new EnrollmentService(db, NullLogger<EnrollmentService>.Instance),
            NullLogger<PaymentService>.Instance);

        var firstPayment = await service.CompleteSimulatedPaymentAsync(
            student.Id, course.CourseId, PaymentMethods.BankCard, " save10 ");

        Assert.True(firstPayment.Succeeded);
        var payment = await db.Payments.SingleAsync();
        Assert.Equal(180m, payment.Amount);
        Assert.Equal(20m, payment.DiscountAmount);
        Assert.Equal(27m, payment.PlatformFeeAmount);
        Assert.Equal(153m, payment.InstructorNetAmount);
        Assert.Equal(1, (await db.Coupons.AsNoTracking().SingleAsync()).UsedCount);

        var secondPayment = await service.CompleteSimulatedPaymentAsync(
            secondStudent.Id, course.CourseId, PaymentMethods.BankCard, "SAVE10");

        Assert.False(secondPayment.Succeeded);
        Assert.Single(await db.Payments.ToListAsync());
    }

    [Fact]
    public async Task Rejecting_an_InstaPay_payment_releases_its_coupon_use()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var instructor = CreateUser(db);
        var student = CreateUser(db);
        var course = Seed.Course(db);
        course.Price = 200m;
        course.InstructorId = instructor.Id;
        db.Coupons.Add(new Coupon
        {
            Code = "SAVE10",
            DiscountPercentage = 10m,
            CourseId = course.CourseId,
            CreatedByUserId = instructor.Id,
            MaxUses = 1,
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            IsActive = true
        });
        await db.SaveChangesAsync();
        var service = new PaymentService(
            db, new EnrollmentService(db, NullLogger<EnrollmentService>.Instance),
            NullLogger<PaymentService>.Instance);

        var submitted = await service.SubmitInstaPayPaymentAsync(
            student.Id, course.CourseId, "SAVE10", "REF-123", "App_Data/PaymentProofs/test.png");
        Assert.True(submitted.Succeeded);
        Assert.Equal(1, (await db.Coupons.AsNoTracking().SingleAsync()).UsedCount);

        var payment = await db.Payments.SingleAsync();
        var rejected = await service.ReviewInstaPayAsync("admin-id", payment.PaymentId, false, null);

        Assert.True(rejected.Succeeded);
        Assert.Equal(0, (await db.Coupons.AsNoTracking().SingleAsync()).UsedCount);
    }

    private static User CreateUser(EcommerceDbContext db)
    {
        var id = Guid.NewGuid().ToString("N");
        var email = $"{id}@example.test";
        var user = new User
        {
            UserName = id,
            NormalizedUserName = id.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            FullName = "Test user",
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }
}
