using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>
/// tblOrder. Text dates and text VendorId stay as text until the post-cutover batch.
/// Verified against the live schema 2026-11-25.
/// </summary>
internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("tblOrder");
        builder.HasKey(e => e.Id).HasName("tblOrder$PrimaryKey");

        builder.Property(e => e.Id).HasColumnName("ID");
        builder.Property(e => e.VendorId).HasColumnName("VendorId").HasMaxLength(255);
        builder.Property(e => e.DateCreatedText).HasColumnName("DateCreated").HasMaxLength(255);
        builder.Property(e => e.DateModifiedText).HasColumnName("DateModified").HasMaxLength(255);
        builder.Property(e => e.Status).HasColumnName("Status").HasMaxLength(20);

        builder.HasIndex(e => e.VendorId, "tblOrder$VendorId");
    }
}
