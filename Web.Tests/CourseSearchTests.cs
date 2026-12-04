using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL.ServicesImplement;
using Web.DAL.Entites;
using Web.DAL.Enums;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class CourseSearchTests
{
    [Fact]
    public async Task Search_excludes_published_courses_pending_approval()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var approved = Seed.Course(db);
        var pending = Seed.Course(db);
        pending.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        await db.SaveChangesAsync();

        var service = new CourseService(db, NullLogger<CourseService>.Instance);
        var results = await service.SearchPublishedAsync(null, null, 1, 12);

        Assert.Contains(results.Items, course => course.CourseId == approved.CourseId);
        Assert.DoesNotContain(results.Items, course => course.CourseId == pending.CourseId);
    }

    [Fact]
    public async Task Catalog_excludes_published_courses_pending_approval()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var approved = Seed.Course(db);
        var pending = Seed.Course(db);
        pending.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        await db.SaveChangesAsync();

        var service = new CourseService(db, NullLogger<CourseService>.Instance);
        var results = await service.GetCatalogAsync();

        Assert.Contains(results, course => course.CourseId == approved.CourseId);
        Assert.DoesNotContain(results, course => course.CourseId == pending.CourseId);
    }

    [Fact]
    public async Task Course_details_hide_lessons_pending_approval()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var course = Seed.Course(db);
        var lesson = Seed.Lesson(db, course);
        lesson.ApprovalStatus = ContentApprovalStatus.PendingApproval;
        await db.SaveChangesAsync();

        var service = new CourseService(db, NullLogger<CourseService>.Instance);
        var details = await service.GetDetailsAsync(course.CourseId);

        Assert.NotNull(details);
        Assert.Empty(details.Lessons);
    }

    [Fact]
    public async Task Search_covers_title_description_category_and_literal_wildcards()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var titleMatch = Seed.Course(db);
        titleMatch.Title = "Alpha course";
        var descriptionMatch = Seed.Course(db);
        descriptionMatch.Title = "Basics";
        descriptionMatch.Descripation = "Arabic programming";
        var categoryMatch = Seed.Course(db);
        categoryMatch.Title = "Other";
        categoryMatch.Category.CategoryName = "Data Science";
        var percentMatch = Seed.Course(db);
        percentMatch.Title = "100% Java";
        var unpublished = Seed.Course(db, published: false);
        unpublished.Title = "Alpha unpublished";
        await db.SaveChangesAsync();

        var service = new CourseService(db, NullLogger<CourseService>.Instance);
        var titleResults = await service.SearchPublishedAsync("ALPHA", null, 1, 12);
        Assert.Single(titleResults.Items, item => item.CourseId == titleMatch.CourseId);
        Assert.DoesNotContain(titleResults.Items, item => item.CourseId == unpublished.CourseId);
        Assert.Contains((await service.SearchPublishedAsync("programming", null, 1, 12)).Items, item => item.CourseId == descriptionMatch.CourseId);
        Assert.Contains((await service.SearchPublishedAsync("science", null, 1, 12)).Items, item => item.CourseId == categoryMatch.CourseId);
        var wildcard = await service.SearchPublishedAsync("%", null, 1, 12);
        Assert.Equal(new[] { percentMatch.CourseId }, wildcard.Items.Select(item => item.CourseId));
        Assert.DoesNotContain(wildcard.Items, item => !item.IsPublished);
        var veryLong = await service.SearchPublishedAsync(new string('x', 10000), null, 1, 12);
        Assert.Empty(veryLong.Items);
    }

    [Fact]
    public async Task Pages_are_stable_and_clamped_to_last_page()
    {
        using var testDb = TestDb.Create();
        var db = testDb.Db;
        var ids = new List<int>();
        for (var index = 0; index < 30; index++)
        {
            var course = Seed.Course(db);
            course.Title = $"Course {index:D2}";
            course.CreatedAt = DateTime.UnixEpoch.AddDays(index);
            ids.Add(course.CourseId);
        }
        await db.SaveChangesAsync();

        var service = new CourseService(db, NullLogger<CourseService>.Instance);
        var pages = new[]
        {
            await service.SearchPublishedAsync(null, null, 1, 12),
            await service.SearchPublishedAsync(null, null, 2, 12),
            await service.SearchPublishedAsync(null, null, 3, 12)
        };
        var orderedIds = pages.SelectMany(page => page.Items).Select(course => course.CourseId).ToArray();
        Assert.Equal(30, orderedIds.Distinct().Count());
        Assert.Equal(6, pages[2].Items.Count);
        Assert.Equal(ids.OrderByDescending(id => id), orderedIds);
        var beyondLast = await service.SearchPublishedAsync(null, null, 99, 12);
        Assert.Equal(3, beyondLast.Page);
        Assert.Equal(6, beyondLast.Items.Count);
    }
}
