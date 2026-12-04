using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Web.DAL.Context;
using Web.DAL.Entites;
using Web.DAL.Enums;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class Phase1ModelTests
{
    [Fact]
    public void Phase1_entities_and_dbsets_are_registered()
    {
        using var testDb = TestDb.Create();
        var entitySets = new[]
        {
            ("PlatformSetting", "PlatformSettings"),
            ("InstructorReview", "InstructorReviews"),
            ("Coupon", "Coupons"),
            ("PayoutRequest", "PayoutRequests"),
            ("DiscussionPost", "DiscussionPosts"),
            ("DiscussionReply", "DiscussionReplies"),
            ("CourseAnnouncement", "CourseAnnouncements"),
            ("Certificate", "Certificates"),
            ("Notification", "Notifications"),
            ("SupportTicket", "SupportTickets"),
            ("Payment", "Payments")
        };

        foreach (var (entityName, setName) in entitySets)
        {
            Assert.NotNull(testDb.Db.Model.FindEntityType($"Web.DAL.Entites.{entityName}"));
            Assert.NotNull(typeof(EcommerceDbContext).GetProperty(setName));
        }
    }

    [Fact]
    public async Task Platform_setting_seed_contains_the_default_commission_and_payout_values()
    {
        using var testDb = TestDb.Create();
        var setting = await testDb.Db.PlatformSettings.SingleAsync();

        Assert.Equal(1, setting.Id);
        Assert.Equal(15.00m, setting.DefaultCommissionPercentage);
        Assert.Equal(200.00m, setting.MinimumPayoutAmount);
        Assert.Equal("baccahub@instapay", setting.InstaPayAddress);
        Assert.Equal("BaccaHub Education", setting.InstaPayAccountName);
    }

    [Fact]
    public void Phase1_money_and_delete_relationship_metadata_matches_the_schema_contract()
    {
        using var testDb = TestDb.Create();
        var model = testDb.Db.Model;
        var course = model.FindEntityType("Web.DAL.Entites.Course");
        var coupon = model.FindEntityType("Web.DAL.Entites.Coupon");

        Assert.NotNull(course);
        Assert.NotNull(coupon);
        Assert.Equal(10, course.FindProperty("Price")!.GetPrecision());
        Assert.Equal(2, course.FindProperty("Price")!.GetScale());
        Assert.Equal(10, course.FindProperty("DiscountPrice")!.GetPrecision());
        Assert.Equal(2, course.FindProperty("DiscountPrice")!.GetScale());

        var courseCategory = course.GetForeignKeys().Single(foreignKey =>
            foreignKey.Properties.Any(property => property.Name == "CategoryId"));
        Assert.Equal(DeleteBehavior.Restrict, courseCategory.DeleteBehavior);

        var couponCourse = coupon.GetForeignKeys().Single(foreignKey =>
            foreignKey.Properties.Any(property => property.Name == "CourseId"));
        Assert.Equal(DeleteBehavior.Restrict, couponCourse.DeleteBehavior);
    }

    [Fact]
    public async Task Lesson_draft_status_is_persisted_when_the_database_default_is_pending()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        var lesson = new Lesson
        {
            CourseId = course.CourseId,
            Title = "Draft lesson",
            Content = "Draft content",
            OrderNumber = 1,
            ApprovalStatus = ContentApprovalStatus.Draft
        };

        db.Lessons.Add(lesson);
        await db.SaveChangesAsync();
        await db.Entry(lesson).ReloadAsync();

        Assert.Equal(ContentApprovalStatus.Draft, lesson.ApprovalStatus);
    }

    [Fact]
    public void Discussion_post_relationships_avoid_sql_server_multiple_cascade_paths()
    {
        using var testDb = TestDb.Create();
        var post = testDb.Db.Model.FindEntityType("Web.DAL.Entites.DiscussionPost")!;
        var courseForeignKey = post.GetForeignKeys().Single(foreignKey =>
            foreignKey.Properties.Any(property => property.Name == "CourseId"));
        var lessonForeignKey = post.GetForeignKeys().Single(foreignKey =>
            foreignKey.Properties.Any(property => property.Name == "LessonId"));

        Assert.Equal(DeleteBehavior.ClientCascade, courseForeignKey.DeleteBehavior);
        Assert.Equal(DeleteBehavior.SetNull, lessonForeignKey.DeleteBehavior);
    }

    [Fact]
    public async Task Coupon_codes_are_stored_in_uppercase()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var student = Seed.Student(db);
        var coupon = new Coupon
        {
            Code = "save10",
            DiscountPercentage = 10,
            CreatedByUserId = student.Id,
            MaxUses = 10,
            ExpiresAt = DateTime.UtcNow.AddDays(1),
            IsActive = true
        };

        db.Coupons.Add(coupon);
        await db.SaveChangesAsync();
        await db.Entry(coupon).ReloadAsync();

        Assert.Equal("SAVE10", coupon.Code);
    }

    [Fact]
    public void BaccaHub_migration_preserves_the_existing_payments_table()
    {
        var options = new DbContextOptionsBuilder<EcommerceDbContext>()
            .UseSqlServer(
                "Server=(local);Database=Phase1MigrationTests;Trusted_Connection=True;TrustServerCertificate=True",
                sqlServer => sqlServer.MigrationsAssembly("Web"))
            .Options;
        using var db = new EcommerceDbContext(options);
        var script = db.Database.GetService<IMigrator>()
            .GenerateScript("20261130173454_m1", "20261201173034_BaccaHubFixesAndQuizzes");

        Assert.False(script.Contains("DROP TABLE [Payments]", StringComparison.OrdinalIgnoreCase));
        Assert.False(script.Contains("CREATE TABLE [Payments]", StringComparison.OrdinalIgnoreCase));
    }
}
