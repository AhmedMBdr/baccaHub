using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL.ServicesImplement;
using Web.BLL;
using Web.DAL.Context;
using Web.DAL.Entites;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class Phase4PayoutServiceTests
{
    [Fact]
    public async Task Commission_percentage_matches_the_completed_payment_history()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var instructor = CreateUser(db);
        var course = Seed.Course(db);
        course.InstructorId = instructor.Id;
        var settings = await db.PlatformSettings.SingleAsync(item => item.Id == 1);
        settings.DefaultCommissionPercentage = 20m;
        db.Payments.Add(new Payment
        {
            UserId = CreateUser(db).Id,
            CourseId = course.CourseId,
            Amount = 300m,
            PaymentMethod = PaymentMethods.BankCard,
            Status = PaymentStatuses.Completed,
            PaymentDate = DateTime.UtcNow,
            OriginalCoursePrice = 300m,
            PlatformFeePercentage = 15m,
            PlatformFeeAmount = 45m,
            InstructorNetAmount = 255m
        });
        await db.SaveChangesAsync();
        var service = new PayoutService(db, NullLogger<PayoutService>.Instance);

        var earnings = await service.GetEarningsAsync(instructor.Id);

        Assert.Equal(15m, earnings!.AppliedCommissionPercentage);
    }

    [Fact]
    public async Task Payout_requests_cannot_exceed_unreserved_instructor_net_earnings()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var instructor = CreateUser(db);
        var course = Seed.Course(db);
        course.InstructorId = instructor.Id;
        await db.SaveChangesAsync();
        db.Payments.Add(new Payment
        {
            UserId = CreateUser(db).Id,
            CourseId = course.CourseId,
            Amount = 300m,
            PaymentMethod = PaymentMethods.BankCard,
            Status = PaymentStatuses.Completed,
            PaymentDate = DateTime.UtcNow,
            OriginalCoursePrice = 300m,
            PlatformFeePercentage = 15m,
            PlatformFeeAmount = 45m,
            InstructorNetAmount = 255m
        });
        await db.SaveChangesAsync();
        var service = new PayoutService(db, NullLogger<PayoutService>.Instance);

        var rejected = await service.RequestAsync(instructor.Id, 300m, "InstaPay", "acct@example");
        Assert.False(rejected.Succeeded);
        Assert.False(await db.PayoutRequests.AnyAsync());

        var requested = await service.RequestAsync(instructor.Id, 200m, "InstaPay", "acct@example");

        Assert.True(requested.Succeeded);
        var earnings = await service.GetEarningsAsync(instructor.Id);
        Assert.Equal(55m, earnings!.AvailableBalance);
        Assert.Equal(200m, earnings.ReservedPayouts);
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
