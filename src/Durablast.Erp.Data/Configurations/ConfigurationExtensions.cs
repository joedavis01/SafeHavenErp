using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>Shared mapping helpers so every configuration states SSMA's conventions the same way.</summary>
internal static class ConfigurationExtensions
{
    /// <summary>SQL default for "now" as SSMA created it.</summary>
    public const string GetDate = "getdate()";

    /// <summary>
    /// Maps the SSMA_TimeStamp rowversion as the concurrency token. Only call this for tables that have the
    /// column (SchemaSnapshot.sql result set 4 lists them).
    /// </summary>
    public static void MapSsmaTimestamp<T>(this EntityTypeBuilder<T> builder, Expression<Func<T, byte[]>> property)
        where T : class
    {
        builder.Property(property)
            .HasColumnName("SSMA_TimeStamp")
            .IsRowVersion();
    }

    /// <summary>SSMA maps Access Date/Time to datetime2(0).</summary>
    public static PropertyBuilder<DateTime?> IsAccessDateTime(this PropertyBuilder<DateTime?> property) =>
        property.HasPrecision(0);

    /// <summary>
    /// A unique index exactly as SSMA created it: no filter. (EF would otherwise add "IS NOT NULL" filters
    /// for nullable columns, which wouldn't match the live database.)
    /// </summary>
    public static IndexBuilder<T> IsUniqueWithoutFilter<T>(this IndexBuilder<T> index)
        where T : class =>
        index.IsUnique().HasFilter(null);
}
