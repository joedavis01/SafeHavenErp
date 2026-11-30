using Durablast.Erp.Services.Options;
using Durablast.Erp.Services.Scanning;
using Microsoft.Extensions.Options;

namespace Durablast.Erp.Tests.Scanning;

public sealed class ScanInputNormalizerTests
{
    private static ScanInputNormalizer Create(string prefix = "", string suffix = "") =>
        new(Options.Create(new ScannerOptions { Prefix = prefix, Suffix = suffix }));

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("  ABC123  ", "ABC123")]
    [InlineData("ABC123\r\n", "ABC123")]
    [InlineData("AB\tC123", "ABC123")]
    public void Trims_and_removes_control_characters(string? raw, string expected)
    {
        Assert.Equal(expected, Create().Normalize(raw));
    }

    [Fact]
    public void Strips_prefix_and_suffix_case_insensitively()
    {
        var normalizer = Create(prefix: "]C1", suffix: "#");

        Assert.Equal("ABC123", normalizer.Normalize("]c1ABC123#"));
    }

    [Fact]
    public void Keeps_the_case_of_the_data()
    {
        Assert.Equal("aBc-12", Create().Normalize("aBc-12"));
    }

    [Fact]
    public void Leaves_input_alone_when_prefix_is_not_present()
    {
        Assert.Equal("ABC123", Create(prefix: "~").Normalize("ABC123"));
    }
}
