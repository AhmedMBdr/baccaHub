using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.RateLimiting;
using Web.BLL;
using Web.Controllers;
using Web.Infrastructure;
using Web.ViewModel;
using Xunit;

namespace Web.Tests;

public sealed class SecurityConfigurationTests
{
    [Fact]
    public void Mvc_uses_global_antiforgery_and_production_hsts_settings()
    {
        var mvc = new MvcOptions();
        SecurityConfiguration.ConfigureMvcSecurity(mvc);
        Assert.Contains(mvc.Filters, filter => filter is AutoValidateAntiforgeryTokenAttribute);

        var hsts = new HstsOptions();
        SecurityConfiguration.ConfigureHsts(hsts);
        Assert.Equal(TimeSpan.FromDays(365), hsts.MaxAge);
        Assert.True(hsts.IncludeSubDomains);
        Assert.False(hsts.Preload);
    }

    [Fact]
    public void Login_and_registration_posts_use_the_auth_rate_limit_policy()
    {
        var login = typeof(AccountController).GetMethod(nameof(AccountController.Login), new[] { typeof(LoginViewModel), typeof(string) });
        var register = typeof(AccountController).GetMethod(nameof(AccountController.Register), new[] { typeof(RegisterViewModel) });
        Assert.Equal(SecurityConfiguration.AuthRateLimitPolicy, login?.GetCustomAttribute<EnableRateLimitingAttribute>()?.PolicyName);
        Assert.Equal(SecurityConfiguration.AuthRateLimitPolicy, register?.GetCustomAttribute<EnableRateLimitingAttribute>()?.PolicyName);
    }

    [Fact]
    public void Student_learning_controller_requires_student_role()
    {
        var authorize = typeof(LessonsController).GetCustomAttribute<Microsoft.AspNetCore.Authorization.AuthorizeAttribute>();
        Assert.Equal(AppRoles.Student, authorize?.Roles);
    }

    [Fact]
    public async Task Eleventh_request_in_a_minute_returns_429()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddRateLimiter(SecurityConfiguration.ConfigureRateLimiter);
        await using var app = builder.Build();
        app.UseRouting();
        app.UseRateLimiter();
        app.MapGet("/", () => Results.Ok()).RequireRateLimiting(SecurityConfiguration.AuthRateLimitPolicy);
        await app.StartAsync();

        var client = app.GetTestClient();
        for (var index = 0; index < 10; index++)
            Assert.Equal(System.Net.HttpStatusCode.OK, (await client.GetAsync("/")).StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.TooManyRequests, (await client.GetAsync("/")).StatusCode);
    }
}
