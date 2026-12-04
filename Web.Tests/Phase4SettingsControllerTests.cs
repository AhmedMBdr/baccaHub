using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Web.Areas.Admin.Controllers;
using Web.Tests.Support;
using Web.ViewModel.Admin;
using Xunit;

namespace Web.Tests;

public sealed class Phase4SettingsControllerTests
{
    [Fact]
    public async Task Settings_page_loads_the_seeded_commission_and_payout_minimum()
    {
        using var testDb = TestDb.Create();
        var controller = new SettingsController(testDb.Db, NullLogger<SettingsController>.Instance);

        var result = await controller.Index();

        var view = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<PlatformSettingsEditViewModel>(view.Model);
        Assert.Equal(15m, model.DefaultCommissionPercentage);
        Assert.Equal(200m, model.MinimumPayoutAmount);
    }
}
