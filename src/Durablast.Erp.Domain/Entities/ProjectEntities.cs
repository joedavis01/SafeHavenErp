namespace Durablast.Erp.Domain.Entities;

/// <summary>
/// A project (tblProject). Text primary key (max 25). There is no status column: a project is closed when
/// DateCompleted is set.
/// </summary>
public class Project
{
    public string Id { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime? DateCreated { get; set; }
    public DateTime? DateStarted { get; set; }
    public DateTime? DateCompleted { get; set; }
    public string? Specifications { get; set; }
    public byte[] RowVersion { get; set; } = [];

    public bool IsCompleted => DateCompleted.HasValue;
}

/// <summary>A bill-of-materials line on a project (tblBOM). No rowversion column on this table.</summary>
public class BomLine
{
    public int Id { get; set; }
    public string? ProjectId { get; set; }
    public string? ItemNumber { get; set; }

    /// <summary>NOT NULL in the DB, default 1.</summary>
    public int Quantity { get; set; } = 1;

    public string? SerialNumber { get; set; }
    public DateTime? DateAdded { get; set; }
    public DateTime? DateModified { get; set; }
}
