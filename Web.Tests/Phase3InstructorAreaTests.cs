using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Web.BLL;
using Web.Controllers;
using Xunit;

namespace Web.Tests;

public sealed class Phase3InstructorAreaTests
{
    [Fact]
    public void Instructor_area_base_requires_the_instructor_role()
    {
        var baseType = typeof(CoursesController).Assembly.GetType(
            "Web.Areas.Instructor.Controllers.InstructorControllerBase");

        Assert.NotNull(baseType);
        Assert.Equal("Instructor", baseType.GetCustomAttribute<AreaAttribute>()?.RouteValue);
        Assert.Equal(AppRoles.Instructor, baseType.GetCustomAttribute<AuthorizeAttribute>()?.Roles);
        Assert.True(baseType.IsSubclassOf(typeof(Controller)));
    }
}
