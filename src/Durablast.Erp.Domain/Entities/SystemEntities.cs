namespace Durablast.Erp.Domain.Entities;

/// <summary>
/// A stored ZPL label template with {Token} parameters (tblLabels). LabelName is unique.
/// ParameterCount / ParameterLength / ParameterNames are the Access editor's token metadata.
/// </summary>
public class LabelTemplate
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Zpl { get; set; }

    /// <summary>Free-text category (default "Item"); a CategoryId FK comes later (plan §2).</summary>
    public string? CategoryText { get; set; }

    public bool? IsActive { get; set; }
    public int? ParameterCount { get; set; }
    public string? ParameterLength { get; set; }
    public string? ParameterNames { get; set; }
    public DateTime? DateCreated { get; set; }
    public DateTime? DateModified { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>A label category: Item, Bin, Shelf, Project, Text (tblLabelCategory). No rowversion column.</summary>
public class LabelCategory
{
    public int Id { get; set; }
    public string? Name { get; set; }
    public string? Comments { get; set; }
}

/// <summary>An indexed PDF: purchase order or mechanical drawing (tblPdfDocuments).</summary>
public class PdfDocument
{
    public int Id { get; set; }
    public string? FileName { get; set; }
    public string? FullPath { get; set; }
    public string? FolderPath { get; set; }

    /// <summary>"Class" column: the document kind (purchase order / mechanical drawing).</summary>
    public string? DocumentClass { get; set; }

    public int? FileSizeBytes { get; set; }
    public DateTime? FileDateModified { get; set; }
    public DateTime? DateAdded { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

/// <summary>
/// A shared setting (tblAppSettings). Keys are in <see cref="Constants.SettingKeys"/>.
/// SettingName + SettingValue is unique. No rowversion column.
/// </summary>
public class AppSetting
{
    public int Id { get; set; }
    public string? Key { get; set; }
    public string? Value { get; set; }
    public string? Value2 { get; set; }
    public string? Value3 { get; set; }
    public DateTime? DateAdded { get; set; }
    public DateTime? DateModified { get; set; }
}

/// <summary>A row in tblErrorLog (written by Access today, and by the app's Serilog sink later).</summary>
public class ErrorLogEntry
{
    public int Id { get; set; }
    public DateTime? ErrorDate { get; set; }
    public int? ErrorNumber { get; set; }
    public string? Description { get; set; }
    public string? ProcedureName { get; set; }
    public string? ModuleName { get; set; }
    public string? UserName { get; set; }
    public string? ComputerName { get; set; }
    public string? DatabaseName { get; set; }
    public string? AdditionalInfo { get; set; }
    public byte[] RowVersion { get; set; } = [];
}
