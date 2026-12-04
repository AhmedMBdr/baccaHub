using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL;
using Web.BLL.ServicesImplement;
using Web.DAL.Entites;
using Web.DAL.Enums;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class AdminUserServiceTests
{
    [Fact]
    public async Task Approving_a_pending_instructor_activates_and_assigns_the_instructor_role()
    {
        using var testDb = TestDb.Create();
        using var provider = CreateIdentityProvider(testDb);
        var userManager = provider.GetRequiredService<UserManager<User>>();
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        await roleManager.CreateAsync(new IdentityRole(AppRoles.Instructor));
        var user = new User
        {
            UserName = "pending@example.test",
            Email = "pending@example.test",
            FullName = "Pending Instructor",
            CredentialFilePath = "App_Data/InstructorDocs/credential.pdf",
            AccountStatus = AccountStatus.PendingApproval,
            CreatedAt = DateTime.UtcNow
        };
        Assert.True((await userManager.CreateAsync(user, "TestPassword123!")).Succeeded);

        var service = new UserAdminService(userManager, roleManager, testDb.Db, NullLogger<UserAdminService>.Instance);
        var result = await service.ApproveInstructorAsync(user.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(AccountStatus.Active, user.AccountStatus);
        Assert.True(user.IsActive);
        Assert.True(await userManager.IsInRoleAsync(user, AppRoles.Instructor));
    }

    [Fact]
    public async Task Deleting_a_user_with_courses_is_blocked()
    {
        using var testDb = TestDb.Create();
        using var provider = CreateIdentityProvider(testDb);
        var userManager = provider.GetRequiredService<UserManager<User>>();
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var user = new User
        {
            UserName = "instructor@example.test",
            Email = "instructor@example.test",
            FullName = "Instructor",
            CreatedAt = DateTime.UtcNow
        };
        Assert.True((await userManager.CreateAsync(user, "TestPassword123!")).Succeeded);
        var course = Seed.Course(testDb.Db);
        course.InstructorId = user.Id;
        await testDb.Db.SaveChangesAsync();

        var service = new UserAdminService(userManager, roleManager, testDb.Db, NullLogger<UserAdminService>.Instance);
        var result = await service.DeleteUserAsync(user.Id);

        Assert.False(result.Succeeded);
        Assert.NotNull(await userManager.FindByIdAsync(user.Id));
    }

    private static ServiceProvider CreateIdentityProvider(TestDb testDb)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityCore<User>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<Web.DAL.Context.EcommerceDbContext>();
        services.AddSingleton(testDb.Db);
        return services.BuildServiceProvider();
    }
}
