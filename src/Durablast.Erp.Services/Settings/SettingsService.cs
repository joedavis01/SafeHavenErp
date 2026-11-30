using Durablast.Erp.Data;
using Microsoft.EntityFrameworkCore;

namespace Durablast.Erp.Services.Settings;

/// <summary>Shared settings from tblAppSettings. Keys come from Domain.Constants.SettingKeys.</summary>
public interface ISettingsService
{
    Task<string?> GetStringAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Null when the setting is missing or not a recognisable yes/no value.</summary>
    Task<bool?> GetBooleanAsync(string key, CancellationToken cancellationToken = default);
}

public sealed class SettingsService(IDbContextFactory<ErpDbContext> contextFactory) : ISettingsService
{
    public async Task<string?> GetStringAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.AppSettings
            .AsNoTracking()
            .Where(s => s.Key == key)
            .Select(s => s.Value)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<bool?> GetBooleanAsync(string key, CancellationToken cancellationToken = default) =>
        ParseBoolean(await GetStringAsync(key, cancellationToken));

    /// <summary>Accepts the values Access wrote: True/False, Yes/No, 1/0 and -1 (Access True).</summary>
    internal static bool? ParseBoolean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim().ToUpperInvariant() switch
        {
            "TRUE" or "YES" or "ON" or "1" or "-1" => true,
            "FALSE" or "NO" or "OFF" or "0" => false,
            _ => null,
        };
    }
}
