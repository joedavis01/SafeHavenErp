using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>
/// tblOrderDetail. Dates are smalldatetime. Only the misspelled EstimatedAvalibilityDate column exists
/// (plan §2 bug #1 confirmed). Existing FK to tblOrder with ON DELETE SET NULL.
/// Verified against the live schema 2026-11-25.
/// </summary>
internal sealed class OrderDetailConfiguration : IEntityTypeConfiguration<OrderDetail>
{
    private const string SmallDateTime = "smalldatetime";

    public void Configure(EntityTypeBuilder<OrderDetail> builder)
    {
        builder.ToTable("tblOrderDetail");
        builder.HasKey(e => e.Id).HasName("tblOrderDetail$PrimaryKey");

        builder.Property(e => e.Id).HasColumnName("ID");
        builder.Property(e => e.OrderId).HasColumnName("OrderId").HasDefaultValueSql("NULL");
        builder.Property(e => e.ItemNumber).HasColumnName("Item").HasMaxLength(255);
        builder.Property(e => e.Quantity).HasColumnName("Qty");
        builder.Property(e => e.DateAdded).HasColumnName("DateAdded").HasColumnType(SmallDateTime);
        builder.Property(e => e.DateOrdered).HasColumnName("DateOrdered").HasColumnType(SmallDateTime);
        builder.Property(e => e.DateModified).HasColumnName("DateModified").HasColumnType(SmallDateTime);
        builder.Property(e => e.DateReceived).HasColumnName("DateReceived").HasColumnType(SmallDateTime);
        builder.Property(e => e.IsBackOrdered).HasColumnName("IsBackOrdered");
        builder.Property(e => e.EstimatedAvailabilityDate).HasColumnName("EstimatedAvalibilityDate").HasColumnType(SmallDateTime);
        builder.Property(e => e.Notes).HasColumnName("Notes").HasMaxLength(255);

        builder.HasIndex(e => e.Id, "IX_tblOrderId"); // duplicates the PK; dropped post-cutover

        builder.HasOne<Order>().WithMany()
            .HasForeignKey(e => e.OrderId)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("FK_tblOrderDetail_tblOrder");
    }
}
