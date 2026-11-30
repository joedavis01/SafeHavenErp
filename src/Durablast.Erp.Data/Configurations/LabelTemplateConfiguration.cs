using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>
/// tblLabels. PrinterId (FK to tblPrinters) arrives in Phase 1 as AddPrintersAndLabelPrinter.
/// Verified against the live schema 2026-11-25.
/// </summary>
internal sealed class LabelTemplateConfiguration : IEntityTypeConfiguration<LabelTemplate>
{
    public void Configure(EntityTypeBuilder<LabelTemplate> builder)
    {
        builder.ToTable("tblLabels");
        builder.HasKey(e => e.Id).HasName("tblLabels$PrimaryKey");

        builder.Property(e => e.Id).HasColumnName("ID");
        builder.Property(e => e.Name).HasColumnName("LabelName").HasMaxLength(255);
        builder.Property(e => e.Zpl).HasColumnName("LabelZPL");
        builder.Property(e => e.DateCreated).HasColumnName("DateCreated").IsAccessDateTime().HasDefaultValueSql(ConfigurationExtensions.GetDate);
        builder.Property(e => e.ParameterCount).HasColumnName("ParameterCount").HasDefaultValueSql("0");
        builder.Property(e => e.ParameterLength).HasColumnName("ParameterLength").HasMaxLength(255);
        builder.Property(e => e.ParameterNames).HasColumnName("ParameterNames").HasMaxLength(255);
        builder.Property(e => e.IsActive).HasColumnName("Active").HasDefaultValueSql("0");
        builder.Property(e => e.CategoryText).HasColumnName("Category").HasMaxLength(255).HasDefaultValueSql("N'Item'");
        builder.Property(e => e.DateModified).HasColumnName("DateModified").IsAccessDateTime().HasDefaultValueSql(ConfigurationExtensions.GetDate);
        builder.MapSsmaTimestamp(e => e.RowVersion);

        builder.HasIndex(e => e.Name, "tblLabels$IX_LabelName").IsUniqueWithoutFilter();
    }
}
