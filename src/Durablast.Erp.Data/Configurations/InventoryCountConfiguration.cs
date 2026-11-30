using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>tblInventoryCount (no location column, no rowversion). Verified against the live schema 2026-11-25.</summary>
internal sealed class InventoryCountConfiguration : IEntityTypeConfiguration<InventoryCount>
{
    public void Configure(EntityTypeBuilder<InventoryCount> builder)
    {
        builder.ToTable("tblInventoryCount");
        builder.HasKey(e => e.Id).HasName("tblInventoryCount$PrimaryKey");

        builder.Property(e => e.Id).HasColumnName("ID");
        builder.Property(e => e.ItemNumber).HasColumnName("Item").HasMaxLength(255);
        builder.Property(e => e.Quantity).HasColumnName("Qty").HasDefaultValueSql("0");
        builder.Property(e => e.CountDate).HasColumnName("DateCount").IsAccessDateTime();
    }
}
