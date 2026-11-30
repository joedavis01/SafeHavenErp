using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>tblBOM. Existing FKs to tblItems and tblProject. Verified against the live schema 2026-11-25.</summary>
internal sealed class BomLineConfiguration : IEntityTypeConfiguration<BomLine>
{
    public void Configure(EntityTypeBuilder<BomLine> builder)
    {
        builder.ToTable("tblBOM");
        builder.HasKey(e => e.Id).HasName("tblBOM$PrimaryKey");

        builder.Property(e => e.Id).HasColumnName("ID");
        builder.Property(e => e.ProjectId).HasColumnName("ProjectID").HasMaxLength(25);
        builder.Property(e => e.ItemNumber).HasColumnName("Item").HasMaxLength(255);

        // NOT NULL with DB default 1 (used by Access inserts). The app always sends its own value.
        builder.Property(e => e.Quantity).HasColumnName("Qty").HasDefaultValueSql("1").ValueGeneratedNever();

        builder.Property(e => e.SerialNumber).HasColumnName("SerialNumber").HasMaxLength(255);
        builder.Property(e => e.DateAdded).HasColumnName("DateAdded").IsAccessDateTime().HasDefaultValueSql(ConfigurationExtensions.GetDate);
        builder.Property(e => e.DateModified).HasColumnName("DateModified").IsAccessDateTime();

        builder.HasOne<Item>().WithMany()
            .HasForeignKey(e => e.ItemNumber)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("tblBOM$tblItemstblBOM");

        builder.HasOne<Project>().WithMany()
            .HasForeignKey(e => e.ProjectId)
            .OnDelete(DeleteBehavior.ClientSetNull)
            .HasConstraintName("FK_tblBOM_tblProject");
    }
}
