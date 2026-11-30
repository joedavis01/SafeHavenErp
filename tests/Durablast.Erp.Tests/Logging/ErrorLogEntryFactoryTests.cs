using System.Runtime.CompilerServices;
using Durablast.Erp.Services.Logging;

namespace Durablast.Erp.Tests.Logging;

public sealed class ErrorLogEntryFactoryTests
{
    private static readonly DateTimeOffset Timestamp = new(2026, 11, 30, 9, 15, 0, TimeSpan.FromHours(-6));

    [Fact]
    public void Maps_an_error_without_exception()
    {
        var entry = ErrorLogEntryFactory.Create(Timestamp, "Error", "Printer missing", null,
            "Durablast.Erp.Services.Printing.PrinterService", "joe", "SHOP-PC1", "DBErp", "0.1.0.3");

        Assert.Equal(Timestamp.LocalDateTime, entry.ErrorDate);
        Assert.Null(entry.ErrorNumber);
        Assert.Equal("Printer missing", entry.Description);
        Assert.Null(entry.ProcedureName);
        Assert.Equal("Durablast.Erp.Services.Printing.PrinterService", entry.ModuleName);
        Assert.Equal("joe", entry.UserName);
        Assert.Equal("SHOP-PC1", entry.ComputerName);
        Assert.Equal("DBErp", entry.DatabaseName);
        Assert.Equal("DurablastERP 0.1.0.3 [Error]", entry.AdditionalInfo);
    }

    [Fact]
    public void Maps_exception_number_procedure_and_details()
    {
        var exception = CaptureThrown();

        var entry = ErrorLogEntryFactory.Create(Timestamp, "Fatal", "Startup failed", exception,
            null, "joe", "SHOP-PC1", null, "0.1.0.3");

        Assert.Equal(exception.HResult, entry.ErrorNumber);
        Assert.Equal(nameof(ThrowForTest), entry.ProcedureName);
        Assert.Equal(ErrorLogEntryFactory.ApplicationName, entry.ModuleName);
        Assert.StartsWith("DurablastERP 0.1.0.3 [Fatal]", entry.AdditionalInfo);
        Assert.Contains(nameof(InvalidOperationException), entry.AdditionalInfo);
    }

    [Fact]
    public void Truncates_text_to_the_column_length()
    {
        var longSource = new string('x', 300);

        var entry = ErrorLogEntryFactory.Create(Timestamp, "Error", "m", null, longSource, "u", "c", null, "1");

        Assert.Equal(ErrorLogEntryFactory.MaxTextLength, entry.ModuleName!.Length);
    }

    private static InvalidOperationException CaptureThrown()
    {
        try
        {
            ThrowForTest();
        }
        catch (InvalidOperationException ex)
        {
            return ex;
        }

        throw new InvalidOperationException("Expected an exception.");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void ThrowForTest() => throw new InvalidOperationException("Boom");
}
