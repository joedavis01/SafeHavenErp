using Durablast.Erp.Data;
using Durablast.Erp.Domain.Constants;
using Durablast.Erp.Services.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Durablast.Erp.Services.Database;

/// <param name="PendingMigrations">Migrations in this build that the database hasn't had yet. Non-empty = refuse to run.</param>
/// <param name="UnknownAppliedMigrations">Migrations the database has that this build doesn't know (an older build).</param>
/// <param name="MaintenanceMode">Null when the setting couldn't be read.</param>
public sealed record DatabaseStatus(
    bool CanConnect,
    string Server,
    string Database,
    IReadOnlyList<string> PendingMigrations,
    IReadOnlyList<string> UnknownAppliedMigrations,
    bool? MaintenanceMode)
{
    public bool SchemaIsCurrent => PendingMigrations.Count == 0;
}

public interface IDatabaseStatusService
{
    Task<DatabaseStatus> CheckAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Startup safety net (CLAUDE.md §2.3): the app never migrates the database itself; it checks the schema and
/// refuses to run against an out-of-date one.
/// </summary>
public sealed class DatabaseStatusService(
    IDbContextFactory<ErpDbContext> contextFactory,
    ISettingsService settings,
    ILogger<DatabaseStatusService> logger) : IDatabaseStatusService
{
    public async Task<DatabaseStatus> CheckAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var connection = db.Database.GetDbConnection();
        var server = connection.DataSource;
        var database = connection.Database;

        bool canConnect;
        try
        {
            canConnect = await db.Database.CanConnectAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Database connection check failed for {Server}/{Database}", server, database);
            canConnect = false;
        }

        if (!canConnect)
        {
            logger.LogWarning("Cannot connect to {Server}/{Database}", server, database);
            return new DatabaseStatus(false, server, database, [], [], null);
        }

        var known = db.Database.GetMigrations().ToHashSet(StringComparer.Ordinal);
        var applied = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToList();
        var pending = known.Except(applied, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        var unknown = applied.Where(m => !known.Contains(m)).ToList();

        if (pending.Count > 0)
        {
            logger.LogError("Database {Database} is missing migrations: {Pending}", database, string.Join(", ", pending));
        }

        if (unknown.Count > 0)
        {
            logger.LogWarning("Database {Database} has migrations this build doesn't know: {Unknown}", database, string.Join(", ", unknown));
        }

        bool? maintenance = null;
        try
        {
            maintenance = await settings.GetBooleanAsync(SettingKeys.MaintenanceMode, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Fails soft until the tblAppSettings mapping is verified against the scaffold.
            logger.LogWarning(ex, "Could not read {Setting} from tblAppSettings. Check AppSettingConfiguration column names", SettingKeys.MaintenanceMode);
        }

        return new DatabaseStatus(true, server, database, pending, unknown, maintenance);
    }
}
