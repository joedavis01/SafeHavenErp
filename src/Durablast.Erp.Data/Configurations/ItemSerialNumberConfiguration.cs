using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>tblItemSerialnumbers. Existing FK to tblItems. Verified against the live schema 2026-11-25.</summary>
internal sealed class ItemSerialNumberConfiguration : IEntityTypeConfiguration<ItemSerialNumber>
{
    public void Configure(EntityTypeBuilder<ItemSerialNumber> builder)
    {
        builder.ToTable("tblItemSerialnumbers");
        builder.HasKey(e => e.Id).HasName("tblItemSerialnumbers$PrimaryKey");

        builder.Property(e => e.Id).HasColumnName("ID");
        builder.Property(e => e.ItemNumber).HasColumnName("Item").HasMaxLength(255);
        builder.Property(e => e.SerialNumber).HasColumnName("Serialnumber").HasMaxLength(255);
        builder.Property(e => e.DateAdded).HasColumnName("DateAdded").IsAccessDateTime().HasDefaultValueSql(ConfigurationExtensions.GetDate);
        builder.Property(e => e.DateModified).HasColumnName("DateModified").IsAccessDateTime();

        builder.HasIndex(e => new { e.ItemNumber, e.SerialNumber }, "tblItemSerialnumbers$IX_ItemSerialnumber").IsUniqueWithoutFilter();

        builder.HasOne<Item>().WithMany()
            .HasForeignKey(e => e.ItemNumber)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("tblItemSerialnumbers$tblItemstblItemSerialnumbers");
    }
}
