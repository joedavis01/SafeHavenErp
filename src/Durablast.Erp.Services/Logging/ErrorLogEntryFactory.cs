using Durablast.Erp.Domain.Entities;

namespace Durablast.Erp.Services.Logging;

/// <summary>
/// Builds a tblErrorLog row from a logged error, in the same shape Access writes (date, number, description,
/// procedure, module, user, computer, database, extra info). Kept free of Serilog so it can be unit tested;
/// the WPF host's ErrorLogDatabaseSink calls it.
/// </summary>
public static class ErrorLogEntryFactory
{
    /// <summary>Length of the nvarchar(255) columns in tblErrorLog.</summary>
    public const int MaxTextLength = 255;

    public const string ApplicationName = "DurablastERP";

    public static ErrorLogEntry Create(
        DateTimeOffset timestamp,
        string level,
        string message,
        Exception? exception,
        string? sourceContext,
        string userName,
        string computerName,
        string? databaseName,
        string appVersion)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(message);

        var header = $"{ApplicationName} {appVersion} [{level}]";

        return new ErrorLogEntry
        {
            ErrorDate = timestamp.LocalDateTime,
            ErrorNumber = exception?.HResult,
            Description = message,
            ProcedureName = Truncate(exception?.TargetSite?.Name),
            ModuleName = Truncate(string.IsNullOrWhiteSpace(sourceContext) ? ApplicationName : sourceContext),
            UserName = Truncate(userName),
            ComputerName = Truncate(computerName),
            DatabaseName = Truncate(databaseName),
            AdditionalInfo = exception is null ? header : $"{header}{Environment.NewLine}{exception}",
        };
    }

    internal static string? Truncate(string? value) =>
        value is null || value.Length <= MaxTextLength ? value : value[..MaxTextLength];
}
