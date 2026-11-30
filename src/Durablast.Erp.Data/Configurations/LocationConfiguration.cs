using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>
/// tblLocation (the live location table; legacy tblLoc is not mapped and retires at cutover).
/// Verified against the live schema 2026-11-25.
/// </summary>
internal sealed class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> builder)
    {
        builder.ToTable("tblLocation");
        builder.HasKey(e => e.Id).HasName("tblLocation$PrimaryKey");

        builder.Property(e => e.Id).HasColumnName("ID");
        builder.Property(e => e.Zone).HasColumnName("Zone").HasMaxLength(1);
        builder.Property(e => e.Aisle).HasColumnName("Aisle");
        builder.Property(e => e.Bay).HasColumnName("Bay");
        builder.Property(e => e.Level).HasColumnName("Level");
        builder.Property(e => e.Bin).HasColumnName("Bin").HasMaxLength(3);
        builder.Property(e => e.IsActive).HasColumnName("Active").HasDefaultValueSql("0");
        builder.Property(e => e.Comments).HasColumnName("Comments").HasMaxLength(255);
        builder.Property(e => e.DateAdded).HasColumnName("DateAdded").IsAccessDateTime().HasDefaultValueSql(ConfigurationExtensions.GetDate);
        builder.Property(e => e.LastModified).HasColumnName("LastModified").IsAccessDateTime().HasDefaultValueSql(ConfigurationExtensions.GetDate);
        builder.Property(e => e.LocationCode).HasColumnName("LocationCode").HasMaxLength(15);
        builder.Property(e => e.LocationCodeFormatted).HasColumnName("LocationCodeFormatted").HasMaxLength(20);
        builder.MapSsmaTimestamp(e => e.RowVersion);

        builder.HasIndex(e => new { e.Zone, e.Aisle, e.Bay, e.Level, e.Bin }, "tblLocation$Location").IsUniqueWithoutFilter();
        builder.HasIndex(e => e.LocationCode, "tblLocation$LocationCode");
        builder.HasIndex(e => e.Level, "tblLocation$Position");
        builder.HasIndex(e => e.Aisle, "tblLocation$Rack");
        builder.HasIndex(e => e.Zone, "tblLocation$Zone");
    }
}
