using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>tblItemLocation. Existing FKs to tblItems and tblLocation. Verified against the live schema 2026-11-25.</summary>
internal sealed class ItemLocationConfiguration : IEntityTypeConfiguration<ItemLocation>
{
    public void Configure(EntityTypeBuilder<ItemLocation> builder)
    {
        builder.ToTable("tblItemLocation");
        builder.HasKey(e => e.Id).HasName("tblItemLocation$PrimaryKey");

        builder.Property(e => e.Id).HasColumnName("ID");
        builder.Property(e => e.ItemNumber).HasColumnName("Item").HasMaxLength(255);
        builder.Property(e => e.LocationId).HasColumnName("LocationID").HasDefaultValueSql("0");
        builder.Property(e => e.QtyAtLocText).HasColumnName("QtyAtLoc").HasMaxLength(255).HasComment("Quantity at Location");
        builder.Ignore(e => e.QuantityAtLocation);

        builder.HasIndex(e => new { e.ItemNumber, e.LocationId }, "tblItemLocation$IX_ItemLocation");

        builder.HasOne<Item>().WithMany()
            .HasForeignKey(e => e.ItemNumber)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("tblItemLocation$tblItemstblItemLocation");

        builder.HasOne<Location>().WithMany()
            .HasForeignKey(e => e.LocationId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("tblItemLocation$tblLocationtblItemLocation");
    }
}
