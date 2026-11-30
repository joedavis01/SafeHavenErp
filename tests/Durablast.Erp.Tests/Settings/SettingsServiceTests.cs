using Durablast.Erp.Services.Settings;

namespace Durablast.Erp.Tests.Settings;

public sealed class SettingsServiceTests
{
    [Theory]
    [InlineData("True", true)]
    [InlineData("yes", true)]
    [InlineData("1", true)]
    [InlineData("-1", true)]
    [InlineData(" on ", true)]
    [InlineData("False", false)]
    [InlineData("NO", false)]
    [InlineData("0", false)]
    [InlineData("off", false)]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("maybe", null)]
    public void Parses_access_style_booleans(string? value, bool? expected)
    {
        Assert.Equal(expected, SettingsService.ParseBoolean(value));
    }
}
