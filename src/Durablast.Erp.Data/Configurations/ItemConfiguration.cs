using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>tblItems. Verified against the live schema (scaffold-reference) 2026-11-25.</summary>
internal sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        builder.ToTable("tblItems");
        builder.HasKey(e => e.ItemNumber).HasName("tblItems$PX");

        builder.Property(e => e.ItemNumber).HasColumnName("Item").HasMaxLength(255);
        builder.Property(e => e.ActiveStatus).HasColumnName("ActiveStatus").HasMaxLength(255);
        builder.Property(e => e.Description).HasColumnName("Description").HasMaxLength(255);
        builder.Property(e => e.Mpn).HasColumnName("MPN").HasMaxLength(255);
        builder.Property(e => e.ItemType).HasColumnName("Type").HasMaxLength(255);
        builder.Property(e => e.Cost).HasColumnName("Cost");
        builder.Property(e => e.UnitOfMeasure).HasColumnName("UM").HasMaxLength(255);
        builder.Property(e => e.PurchasingUnitOfMeasure).HasColumnName("PurchasingUM").HasMaxLength(255);
        builder.Property(e => e.Price).HasColumnName("Price");
        builder.Property(e => e.QuantityOnHand).HasColumnName("QOH").HasComment("Quantity On Hand");
        builder.Property(e => e.QuantityOnSalesOrder).HasColumnName("QOO").HasComment("Quantity On Sales Order");
        builder.Property(e => e.MinQuantity).HasColumnName("Min");
        builder.Property(e => e.QuantityOnPurchaseOrder).HasColumnName("QPO").HasComment("Quantity On PO");
        builder.Property(e => e.UnitOfMeasureSet).HasColumnName("UMSet").HasMaxLength(255);
        builder.Property(e => e.MaxQuantity).HasColumnName("Max");
        builder.Property(e => e.Vendor).HasColumnName("Vendor").HasMaxLength(255);
        builder.Property(e => e.IsSerialized).HasColumnName("IsSerialized").HasDefaultValueSql("0");
        builder.Property(e => e.ShelfCountText).HasColumnName("ShelfCount").HasMaxLength(255)
            .HasComment("ShelfCount is used for realtime status and will be compared to the QOH from QB to determine Inventory accuracy. All allocations will use this column");

        // Non-QB search codes (UPC, QR, other scannable codes). "Uset5" is the DB's spelling.
        builder.Property(e => e.SearchCode1).HasColumnName("User1").HasMaxLength(255);
        builder.Property(e => e.SearchCode2).HasColumnName("User2").HasMaxLength(255);
        builder.Property(e => e.SearchCode3).HasColumnName("User3").HasMaxLength(255);
        builder.Property(e => e.SearchCode4).HasColumnName("User4").HasMaxLength(255);
        builder.Property(e => e.SearchCode5).HasColumnName("Uset5").HasMaxLength(255);

        builder.Property(e => e.WebLink).HasColumnName("WebLink").HasComment("Web Link for item");
        builder.Property(e => e.DateAdded).HasColumnName("DateAdded").IsAccessDateTime();
        builder.Property(e => e.DateModified).HasColumnName("DateModified").IsAccessDateTime();
        builder.Property(e => e.LastLabelPrinted).HasColumnName("LastLabelPrinted").IsAccessDateTime();
        builder.Property(e => e.DefaultLabel).HasColumnName("DefaultLabel").HasMaxLength(50);
        builder.MapSsmaTimestamp(e => e.RowVersion);

        builder.HasIndex(e => e.ActiveStatus, "tblItems$IX_ActiveStatus");
        builder.HasIndex(e => e.Description, "tblItems$IX_Description");
        builder.HasIndex(e => e.Mpn, "tblItems$IX_MPN");
        builder.HasIndex(e => e.ItemType, "tblItems$IX_Type");
        builder.HasIndex(e => e.Vendor, "tblItems$IX_Vendor");
        builder.HasIndex(e => e.ItemNumber, "tblItems$IX_tblItems_Item"); // duplicates the PK; dropped post-cutover
    }
}
