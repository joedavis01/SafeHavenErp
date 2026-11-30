namespace Durablast.Erp.Domain.Entities;

/// <summary>
/// An inventory item (tblItems). Most fields come from the QuickBooks export and are read-only in this app.
/// SearchCode1–5 are the non-QB scannable codes (UPC, QR, …) stored in User1–User4 and Uset5.
/// Mapping verified against the live schema 2026-11-25.
/// </summary>
public class Item
{
    /// <summary>The QB item number. Text primary key. Don't assume it survives a QB rename; QbListId will.</summary>
    public string ItemNumber { get; set; } = string.Empty;

    /// <summary>QB "Active Status" text (e.g. Active / Not-active).</summary>
    public string? ActiveStatus { get; set; }

    public string? Description { get; set; }
    public string? Mpn { get; set; }

    /// <summary>QB item type (Inventory Part, Non-inventory Part, Group, Inventory Assembly).</summary>
    public string? ItemType { get; set; }

    public double? Cost { get; set; }
    public double? Price { get; set; }
    public string? UnitOfMeasure { get; set; }
    public string? PurchasingUnitOfMeasure { get; set; }
    public string? UnitOfMeasureSet { get; set; }

    public double? QuantityOnHand { get; set; }
    public double? QuantityOnSalesOrder { get; set; }
    public double? QuantityOnPurchaseOrder { get; set; }
    public double? MinQuantity { get; set; }
    public double? MaxQuantity { get; set; }

    /// <summary>QB preferred vendor name.</summary>
    public string? Vendor { get; set; }

    public bool? IsSerialized { get; set; }

    /// <summary>
    /// ShelfCount column (text until cutover). Per the DB comment: the real-time shelf quantity, compared with QB's
    /// QOH to measure inventory accuracy; all allocations use it.
    /// </summary>
    public string? ShelfCountText { get; set; }

    public string? SearchCode1 { get; set; }
    public string? SearchCode2 { get; set; }
    public string? SearchCode3 { get; set; }
    public string? SearchCode4 { get; set; }
    public string? SearchCode5 { get; set; }

    public string? WebLink { get; set; }

    /// <summary>DefaultLabel column, nvarchar(50). What it holds (label ID or name) is checked in Phase 1.</summary>
    public string? DefaultLabel { get; set; }

    public DateTime? DateAdded { get; set; }
    public DateTime? DateModified { get; set; }
    public DateTime? LastLabelPrinted { get; set; }

    /// <summary>SSMA_TimeStamp rowversion: concurrency token.</summary>
    public byte[] RowVersion { get; set; } = [];
}
