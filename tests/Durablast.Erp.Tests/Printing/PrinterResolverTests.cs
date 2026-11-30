using Durablast.Erp.Services.Options;
using Durablast.Erp.Services.Printing;
using Microsoft.Extensions.Options;

namespace Durablast.Erp.Tests.Printing;

public sealed class PrinterResolverTests
{
    private sealed class FakeCatalog(string? defaultPrinter) : IWindowsPrinterCatalog
    {
        public IReadOnlyList<string> GetInstalledPrinters() => defaultPrinter is null ? [] : [defaultPrinter];

        public string? GetDefaultPrinter() => defaultPrinter;
    }

    private static PrinterResolver Create(PrinterOptions options, string? windowsDefault = null) =>
        new(Options.Create(options), new FakeCatalog(windowsDefault));

    [Fact]
    public void Workstation_map_wins_and_matches_case_insensitively()
    {
        var options = new PrinterOptions { DefaultPrinter = "Office Laser" };
        options.WorkstationMap["Shop Zebra"] = "ZDesigner ZD410-203dpi ZPL";

        var result = Create(options, "Windows Default").Resolve("shop zebra");

        Assert.True(result.IsResolved);
        Assert.Equal("ZDesigner ZD410-203dpi ZPL", result.PrinterName);
        Assert.Equal("Workstation map", result.Source);
    }

    [Fact]
    public void Configured_default_is_used_when_not_mapped()
    {
        var result = Create(new PrinterOptions { DefaultPrinter = "Receiving Zebra" }, "Windows Default").Resolve("Shop Zebra");

        Assert.Equal("Receiving Zebra", result.PrinterName);
        Assert.Equal("Configured default", result.Source);
    }

    [Fact]
    public void Windows_default_is_the_last_fallback()
    {
        var result = Create(new PrinterOptions(), "Windows Default").Resolve("Shop Zebra");

        Assert.Equal("Windows Default", result.PrinterName);
        Assert.Equal("Windows default", result.Source);
    }

    [Fact]
    public void Nothing_resolves_names_the_logical_printer()
    {
        var result = Create(new PrinterOptions()).Resolve("Shop Zebra");

        Assert.False(result.IsResolved);
        Assert.Null(result.PrinterName);
        Assert.Contains("Shop Zebra", result.Message);
    }
}
