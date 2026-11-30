using Durablast.Erp.Services.Printing;

namespace Durablast.Erp.Tests.Printing;

public sealed class ZplTemplateTests
{
    private static Dictionary<string, string?> Values(params (string Key, string? Value)[] pairs) =>
        pairs.ToDictionary(p => p.Key, p => p.Value, StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Replaces_tokens()
    {
        var zpl = ZplTemplate.Render("^XA^FD{Item}^FS^FD{Description}^FS^XZ", Values(("item", "BOLT-1"), ("Description", "Bolt 3/8")));

        Assert.Equal("^XA^FDBOLT-1^FS^FDBolt 3/8^FS^XZ", zpl);
    }

    [Fact]
    public void Leaves_unknown_tokens_visible()
    {
        Assert.Equal("^FD{Missing}^FS", ZplTemplate.Render("^FD{Missing}^FS", Values()));
    }

    [Fact]
    public void Strips_zpl_control_characters_from_values()
    {
        var zpl = ZplTemplate.Render("^FD{Description}^FS", Values(("Description", "50% ^XZ off ~JA")));

        Assert.Equal("^FD50% XZ off JA^FS", zpl);
    }

    [Fact]
    public void Null_values_render_empty()
    {
        Assert.Equal("^FD^FS", ZplTemplate.Render("^FD{Mpn}^FS", Values(("Mpn", null))));
    }

    [Fact]
    public void Finds_distinct_tokens_in_order()
    {
        var tokens = ZplTemplate.FindTokens("{Item} {Description} {item} {Qty}");

        Assert.Equal(new[] { "Item", "Description", "Qty" }, tokens);
    }

    [Fact]
    public void Test_label_has_only_the_expected_tokens()
    {
        Assert.Equal(new[] { "Workstation", "Printer", "Timestamp" }, ZplTemplate.FindTokens(ZplTestLabel.Template));
    }
}
