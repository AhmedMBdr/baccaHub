using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL.ServicesImplement;
using Web.DAL.Entites;
using Web.DAL.Enums;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class IdentitySeedServiceTests
{
    [Fact]
    public async Task Seed_creates_the_instructor_role()
    {
        using var testDb = TestDb.Create();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityCore<User>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<Web.DAL.Context.EcommerceDbContext>();
        services.AddSingleton(testDb.Db);

        using var provider = services.BuildServiceProvider();
        var service = new IdentitySeedService(
            provider.GetRequiredService<RoleManager<IdentityRole>>(),
            provider.GetRequiredService<UserManager<User>>(),
            NullLogger<IdentitySeedService>.Instance);

        await service.SeedAsync(null, null, null);

        Assert.True(await provider.GetRequiredService<RoleManager<IdentityRole>>()
            .RoleExistsAsync("Instructor"));
    }

    [Fact]
    public async Task Seed_creates_a_configured_active_instructor_account()
    {
        using var testDb = TestDb.Create();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityCore<User>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<Web.DAL.Context.EcommerceDbContext>();
        services.AddSingleton(testDb.Db);

        using var provider = services.BuildServiceProvider();
        var userManager = provider.GetRequiredService<UserManager<User>>();
        var service = new IdentitySeedService(
            provider.GetRequiredService<RoleManager<IdentityRole>>(),
            userManager,
            NullLogger<IdentitySeedService>.Instance);

        await service.SeedAsync(null, null, null, "instructor@example.test", "TestPassword123!", "Test Instructor");

        var instructor = await userManager.FindByEmailAsync("instructor@example.test");
        Assert.NotNull(instructor);
        Assert.Equal(AccountStatus.Active, instructor.AccountStatus);
        Assert.True(instructor.IsActive);
        Assert.True(await userManager.IsInRoleAsync(instructor, "Instructor"));
    }
}
