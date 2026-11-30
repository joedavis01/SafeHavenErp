using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>
/// tblAppSettings (no rowversion). Phase 0 reads MaintenanceMode from here at startup.
/// Verified against the live schema 2026-11-25.
/// </summary>
internal sealed class AppSettingConfiguration : IEntityTypeConfiguration<AppSetting>
{
    public void Configure(EntityTypeBuilder<AppSetting> builder)
    {
        builder.ToTable("tblAppSettings");
        builder.HasKey(e => e.Id).HasName("tblAppSettings$ix_PK");

        builder.Property(e => e.Id).HasColumnName("Id");
        builder.Property(e => e.Key).HasColumnName("SettingName").HasMaxLength(255);
        builder.Property(e => e.Value).HasColumnName("SettingValue").HasMaxLength(255);
        builder.Property(e => e.Value2).HasColumnName("SettingValue2").HasMaxLength(255);
        builder.Property(e => e.Value3).HasColumnName("SettingValue3").HasMaxLength(255);
        builder.Property(e => e.DateAdded).HasColumnName("DateAdded").IsAccessDateTime();
        builder.Property(e => e.DateModified).HasColumnName("DateModified").IsAccessDateTime();

        builder.HasIndex(e => new { e.Key, e.Value }, "tblAppSettings$ix_SettingValue").IsUniqueWithoutFilter();
    }
}
