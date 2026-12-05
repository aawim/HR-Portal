using HRM.Helpers;
using Xunit;

namespace HRM.UI.UnitTests;

public sealed class TalentPermissionPresentationTests
{
    [Theory]
    [InlineData("Talent.View")]
    [InlineData("Talent.ManageFrameworks")]
    [InlineData("Talent.ManageCycles")]
    [InlineData("Talent.ViewAnalytics")]
    public void Talent_permissions_use_the_dedicated_configuration_group(string key)
        => Assert.Equal("talent", AccessControlUiHelper.ResolveModule(key).Key);
}
