using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>tblPdfDocuments. Verified against the live schema 2026-11-25.</summary>
internal sealed class PdfDocumentConfiguration : IEntityTypeConfiguration<PdfDocument>
{
    public void Configure(EntityTypeBuilder<PdfDocument> builder)
    {
        builder.ToTable("tblPdfDocuments");
        builder.HasKey(e => e.Id).HasName("tblPdfDocuments$ix_Pk");

        builder.Property(e => e.Id).HasColumnName("Id");
        builder.Property(e => e.FileName).HasColumnName("FileName").HasMaxLength(255);
        builder.Property(e => e.FullPath).HasColumnName("FullPath");
        builder.Property(e => e.FolderPath).HasColumnName("FolderPath");
        builder.Property(e => e.DateAdded).HasColumnName("DateAdded").IsAccessDateTime();
        builder.Property(e => e.FileDateModified).HasColumnName("FileDateModified").IsAccessDateTime();
        builder.Property(e => e.FileSizeBytes).HasColumnName("FileSizeBytes").HasDefaultValueSql("0");
        builder.Property(e => e.DocumentClass).HasColumnName("Class").HasMaxLength(255);
        builder.MapSsmaTimestamp(e => e.RowVersion);
    }
}
