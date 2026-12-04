using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Web.BLL.DTOs;
using Web.BLL.ServicesImplement;
using Web.BLL.ServicesInterfaces;
using Web.DAL.Entites;
using Web.DAL.Enums;
using Web.Tests.Support;
using Xunit;

namespace Web.Tests;

public sealed class InstructorRegistrationTests
{
    [Fact]
    public async Task Registration_saves_the_credential_without_activating_or_signing_in_the_instructor()
    {
        using var testDb = TestDb.Create();
        var storage = new RecordingCredentialStorage();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHttpContextAccessor();
        services.AddAuthentication();
        services.AddIdentityCore<User>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<Web.DAL.Context.EcommerceDbContext>()
            .AddSignInManager();
        services.AddSingleton(testDb.Db);
        services.AddSingleton<IInstructorDocumentStorage>(storage);

        using var provider = services.BuildServiceProvider();
        var userManager = provider.GetRequiredService<UserManager<User>>();
        var service = new AuthService(
            userManager,
            provider.GetRequiredService<SignInManager<User>>(),
            NullLogger<AuthService>.Instance,
            storage);

        var result = await service.RegisterInstructorAsync(
            new RegisterDto
            {
                FullName = "Test Instructor",
                Email = "new-instructor@example.test",
                Password = "TestPassword123!"
            },
            new MemoryStream([1, 2, 3]),
            "resume.pdf",
            "application/pdf",
            3);

        Assert.True(result.Succeeded);
        var instructor = await userManager.FindByEmailAsync("new-instructor@example.test");
        Assert.NotNull(instructor);
        Assert.Equal(AccountStatus.PendingApproval, instructor.AccountStatus);
        Assert.Equal("App_Data/InstructorDocs/credential.pdf", instructor.CredentialFilePath);
        Assert.Empty(await userManager.GetRolesAsync(instructor));
        Assert.Equal("resume.pdf", instructor.CredentialOriginalFileName);
        Assert.Equal(1, storage.SaveCount);
    }

    private sealed class RecordingCredentialStorage : IInstructorDocumentStorage
    {
        public int SaveCount { get; private set; }

        public Task<string> SaveAsync(Stream content, string fileName, string contentType, CancellationToken cancellationToken = default)
        {
            SaveCount++;
            return Task.FromResult("App_Data/InstructorDocs/credential.pdf");
        }

        public string GetFullPath(string relativePath)
        {
            return relativePath;
        }

        public Task DeleteAsync(string relativePath, CancellationToken cancellationToken = default)
        {
            return Task.CompletedTask;
        }
    }
}
