namespace Durablast.Erp.Domain.Entities;

/// <summary>
/// A purchase order header (tblOrder). DateCreated/DateModified and VendorId are text columns until cutover,
/// so they're kept as text here. No rowversion column on this table.
/// </summary>
public class Order
{
    public int Id { get; set; }
    public string? VendorId { get; set; }
    public string? DateCreatedText { get; set; }
    public string? DateModifiedText { get; set; }
    public string? Status { get; set; }
}

/// <summary>
/// An order line (tblOrderDetail). Dates are smalldatetime. There is no received-quantity column: a partial
/// receipt splits the line, and IsBackOrdered marks the remainder. No rowversion column on this table.
/// </summary>
public class OrderDetail
{
    public int Id { get; set; }

    /// <summary>Nullable; FK to tblOrder with ON DELETE SET NULL. Access backorder lines lose it (plan §2 bug #3).</summary>
    public int? OrderId { get; set; }

    public string ItemNumber { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime DateAdded { get; set; }
    public DateTime? DateOrdered { get; set; }
    public DateTime? DateModified { get; set; }
    public DateTime? DateReceived { get; set; }
    public bool IsBackOrdered { get; set; }

    /// <summary>The DB column is spelled EstimatedAvalibilityDate (plan §2 bug #1, confirmed).</summary>
    public DateTime? EstimatedAvailabilityDate { get; set; }

    public string? Notes { get; set; }
}

/// <summary>A vendor (tblVendors). DateAdded is a text column until cutover.</summary>
public class Vendor
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? ContactName { get; set; }
    public string? Phone { get; set; }
    public bool? IsActive { get; set; }
    public string? DateAddedText { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
