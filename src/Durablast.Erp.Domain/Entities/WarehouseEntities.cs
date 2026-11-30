using System.Globalization;

namespace Durablast.Erp.Domain.Entities;

/// <summary>
/// A warehouse location (tblLocation). Zone-Aisle-Bay-Level-Bin is unique.
/// LocationCode (15) and LocationCodeFormatted (20, e.g. Z-01-02-03-B00) are stored, not computed.
/// </summary>
public class Location
{
    public int Id { get; set; }
    public string Zone { get; set; } = string.Empty;
    public int Aisle { get; set; }
    public int Bay { get; set; }
    public int Level { get; set; }
    public string Bin { get; set; } = string.Empty;
    public bool? IsActive { get; set; }
    public string? Comments { get; set; }
    public DateTime? DateAdded { get; set; }
    public DateTime? LastModified { get; set; }
    public string? LocationCode { get; set; }
    public string? LocationCodeFormatted { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// An item assigned to a location with a quantity (tblItemLocation). No rowversion column on this table.
/// QtyAtLoc is a text column until cutover; use <see cref="QuantityAtLocation"/> to read it as a number.
/// </summary>
public class ItemLocation
{
    public int Id { get; set; }
    public string? ItemNumber { get; set; }
    public int? LocationId { get; set; }

    /// <summary>Raw text value of QtyAtLoc (text column until the post-cutover type fix).</summary>
    public string? QtyAtLocText { get; set; }

    public int? QuantityAtLocation =>
        int.TryParse(QtyAtLocText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var qty) ? qty : null;
}

/// <summary>
/// A bin count record (tblInventoryCount). Note: the table has no location column, so a count isn't tied to
/// a location today (affects Phase 2 design).
/// </summary>
public class InventoryCount
{
    public int Id { get; set; }
    public string? ItemNumber { get; set; }
    public int? Quantity { get; set; }
    public DateTime? CountDate { get; set; }
}

/// <summary>A serial number recorded against an item (tblItemSerialnumbers). Item + serial is unique.</summary>
public class ItemSerialNumber
{
    public int Id { get; set; }
    public string? ItemNumber { get; set; }
    public string? SerialNumber { get; set; }
    public DateTime? DateAdded { get; set; }
    public DateTime? DateModified { get; set; }
}
