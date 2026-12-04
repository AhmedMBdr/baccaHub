using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL.DTOs;
using Web.BLL.ServicesImplement;
using Web.DAL.Context;
using Web.DAL.Entites;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class Phase4CouponServiceTests
{
    [Fact]
    public async Task Instructor_can_create_coupon_only_for_an_owned_course()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var instructor = CreateUser(db);
        var otherInstructor = CreateUser(db);
        var ownedCourse = Seed.Course(db);
        ownedCourse.InstructorId = instructor.Id;
        var otherCourse = Seed.Course(db);
        otherCourse.InstructorId = otherInstructor.Id;
        await db.SaveChangesAsync();
        var service = new CouponService(db, NullLogger<CouponService>.Instance);
        var expiresAt = DateTime.UtcNow.AddDays(10);

        var denied = await service.CreateAsync(instructor.Id, false, new CouponCreateDto
        {
            Code = "other-course",
            DiscountPercentage = 10,
            CourseId = otherCourse.CourseId,
            MaxUses = 10,
            ExpiresAt = expiresAt
        });

        Assert.False(denied.Succeeded);
        Assert.False(await db.Coupons.AnyAsync());

        var created = await service.CreateAsync(instructor.Id, false, new CouponCreateDto
        {
            Code = " save10 ",
            DiscountPercentage = 10,
            CourseId = ownedCourse.CourseId,
            MaxUses = 10,
            ExpiresAt = expiresAt
        });

        Assert.True(created.Succeeded);
        Assert.Equal("SAVE10", (await db.Coupons.SingleAsync()).Code);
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
            FullName = "Test instructor",
            CreatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        db.SaveChanges();
        return user;
    }
}
