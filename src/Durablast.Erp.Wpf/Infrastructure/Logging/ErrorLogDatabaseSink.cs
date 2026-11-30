using System.Globalization;
using System.Threading.Channels;
using Durablast.Erp.Data;
using Durablast.Erp.Services.Logging;
using Microsoft.EntityFrameworkCore;
using Serilog.Core;
using Serilog.Debugging;
using Serilog.Events;

namespace Durablast.Erp.Wpf.Infrastructure.Logging;

/// <summary>
/// Serilog sink that writes Error and Fatal events to tblErrorLog (CLAUDE.md §3 Logging), next to the Access
/// front end's own entries.
/// <list type="bullet">
/// <item>Never blocks the caller: events are queued and written on a background task.</item>
/// <item>Never loops: events from EF Core / SqlClient are skipped, and failures to write go to Serilog's
/// SelfLog, not back into the log. The rolling file always has the full detail.</item>
/// <item>Bounded: if the database is unreachable and the queue fills up, extra events are dropped here
/// (they're still in the file).</item>
/// </list>
/// </summary>
internal sealed class ErrorLogDatabaseSink : ILogEventSink, IDisposable
{
    private const int QueueCapacity = 500;
    private static readonly TimeSpan FlushTimeout = TimeSpan.FromSeconds(3);

    private readonly IDbContextFactory<ErpDbContext> _contextFactory;
    private readonly string _appVersion;
    private readonly Channel<LogEvent> _queue = Channel.CreateBounded<LogEvent>(
        new BoundedChannelOptions(QueueCapacity) { FullMode = BoundedChannelFullMode.DropWrite, SingleReader = true });
    private readonly Task _writer;

    public ErrorLogDatabaseSink(IDbContextFactory<ErpDbContext> contextFactory, string appVersion)
    {
        _contextFactory = contextFactory;
        _appVersion = appVersion;
        _writer = Task.Run(WriteQueuedEventsAsync);
    }

    public void Emit(LogEvent logEvent)
    {
        if (IsFromDataAccess(logEvent))
        {
            return;
        }

        _queue.Writer.TryWrite(logEvent);
    }

    public void Dispose()
    {
        _queue.Writer.TryComplete();
        if (!_writer.Wait(FlushTimeout))
        {
            SelfLog.WriteLine("ErrorLogDatabaseSink: queued errors not written to tblErrorLog before shutdown.");
        }
    }

    private async Task WriteQueuedEventsAsync()
    {
        await foreach (var logEvent in _queue.Reader.ReadAllAsync())
        {
            try
            {
                await using var db = await _contextFactory.CreateDbContextAsync();
                var entry = ErrorLogEntryFactory.Create(
                    logEvent.Timestamp,
                    logEvent.Level.ToString(),
                    logEvent.RenderMessage(CultureInfo.InvariantCulture),
                    logEvent.Exception,
                    SourceContextOf(logEvent),
                    Environment.UserName,
                    Environment.MachineName,
                    db.Database.GetDbConnection().Database,
                    _appVersion);

                db.ErrorLog.Add(entry);
                await db.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                SelfLog.WriteLine("ErrorLogDatabaseSink could not write to tblErrorLog: {0}", ex);
            }
        }
    }

    private static string? SourceContextOf(LogEvent logEvent) =>
        logEvent.Properties.TryGetValue(Serilog.Core.Constants.SourceContextPropertyName, out var value)
        && value is ScalarValue { Value: string source }
            ? source
            : null;

    /// <summary>A database failure must not try to log itself into the database.</summary>
    private static bool IsFromDataAccess(LogEvent logEvent) =>
        SourceContextOf(logEvent) is { } source
        && (source.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
            || source.StartsWith("Microsoft.Data.SqlClient", StringComparison.Ordinal));
}
