using Durablast.Erp.Domain.Scanning;
using Durablast.Erp.Services.Scanning;

namespace Durablast.Erp.Tests.Scanning;

public sealed class ScanCommandParserTests
{
    [Theory]
    [InlineData("QTY5", 5)]
    [InlineData("qty1000", 1000)]
    [InlineData("Qty1", 1)]
    [InlineData("QTY025", 25)]
    public void Quantity_commands_are_parsed(string input, int expected)
    {
        var token = ScanCommandParser.Parse(input);

        Assert.Equal(ScanCommandKind.Quantity, token.Kind);
        Assert.Equal(expected, token.Quantity);
        Assert.True(token.IsCommand);
    }

    [Theory]
    [InlineData("QTY0")]
    [InlineData("QTY1001")]
    [InlineData("QTY99999999999")]
    public void Quantity_outside_range_is_invalid(string input)
    {
        Assert.Equal(ScanCommandKind.InvalidQuantity, ScanCommandParser.Parse(input).Kind);
    }

    [Theory]
    [InlineData("ADD", ScanCommandKind.Add)]
    [InlineData("assign", ScanCommandKind.Add)]
    [InlineData("+", ScanCommandKind.Add)]
    [InlineData("RETURN", ScanCommandKind.Return)]
    [InlineData("remove", ScanCommandKind.Return)]
    [InlineData("-", ScanCommandKind.Return)]
    [InlineData("SAVE", ScanCommandKind.Accept)]
    [InlineData("Accept", ScanCommandKind.Accept)]
    [InlineData("enter", ScanCommandKind.Accept)]
    [InlineData("CLEAR", ScanCommandKind.Clear)]
    [InlineData("reset", ScanCommandKind.Clear)]
    [InlineData("Cancel", ScanCommandKind.Clear)]
    public void Command_aliases_are_recognised_case_insensitively(string input, ScanCommandKind expected)
    {
        Assert.Equal(expected, ScanCommandParser.Parse(input).Kind);
    }

    [Theory]
    [InlineData("ABC-123")]
    [InlineData("QTY")]
    [InlineData("QTYX")]
    [InlineData("QTY-5")]
    [InlineData("Z-01-02-03-B00")]
    [InlineData("012345678905")]
    public void Everything_else_is_data(string input)
    {
        var token = ScanCommandParser.Parse(input);

        Assert.Equal(ScanCommandKind.Data, token.Kind);
        Assert.False(token.IsCommand);
        Assert.Equal(input, token.Text);
    }
}
