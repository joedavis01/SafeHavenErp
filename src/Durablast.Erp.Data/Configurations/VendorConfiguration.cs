using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>tblVendors. DateAdded is text until cutover. Verified against the live schema 2026-11-25.</summary>
internal sealed class VendorConfiguration : IEntityTypeConfiguration<Vendor>
{
    public void Configure(EntityTypeBuilder<Vendor> builder)
    {
        builder.ToTable("tblVendors");
        builder.HasKey(e => e.Id).HasName("tblVendors$PrimaryKey");

        builder.Property(e => e.Id).HasColumnName("ID");
        builder.Property(e => e.Name).HasColumnName("VendorName").HasMaxLength(255);
        builder.Property(e => e.ContactName).HasColumnName("ContactName").HasMaxLength(255);
        builder.Property(e => e.Phone).HasColumnName("Phone").HasMaxLength(255);
        builder.Property(e => e.IsActive).HasColumnName("IsActive").HasDefaultValueSql("0");
        builder.Property(e => e.DateAddedText).HasColumnName("DateAdded").HasMaxLength(255);
        builder.MapSsmaTimestamp(e => e.RowVersion);
    }
}
