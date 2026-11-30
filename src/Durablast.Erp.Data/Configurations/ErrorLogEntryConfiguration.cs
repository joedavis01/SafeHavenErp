using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>tblErrorLog. Verified against the live schema 2026-11-25; the Serilog sink can now be built on it.</summary>
internal sealed class ErrorLogEntryConfiguration : IEntityTypeConfiguration<ErrorLogEntry>
{
    public void Configure(EntityTypeBuilder<ErrorLogEntry> builder)
    {
        builder.ToTable("tblErrorLog");
        builder.HasKey(e => e.Id).HasName("tblErrorLog$PK_tblErrorLog");

        builder.Property(e => e.Id).HasColumnName("ErrorLogId");
        builder.Property(e => e.ErrorDate).HasColumnName("ErrorDate").IsAccessDateTime();
        builder.Property(e => e.ErrorNumber).HasColumnName("ErrorNumber");
        builder.Property(e => e.Description).HasColumnName("ErrorDescription");
        builder.Property(e => e.ProcedureName).HasColumnName("ProcedureName").HasMaxLength(255);
        builder.Property(e => e.ModuleName).HasColumnName("ModuleName").HasMaxLength(255);
        builder.Property(e => e.UserName).HasColumnName("UserName").HasMaxLength(255);
        builder.Property(e => e.ComputerName).HasColumnName("ComputerName").HasMaxLength(255);
        builder.Property(e => e.DatabaseName).HasColumnName("DatabaseName").HasMaxLength(255);
        builder.Property(e => e.AdditionalInfo).HasColumnName("AdditionalInfo");
        builder.MapSsmaTimestamp(e => e.RowVersion);

        builder.HasIndex(e => e.ErrorDate, "tblErrorLog$IX_tblErrorLog_ErrorDate");
    }
}
