using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>tblProject. Text primary key "ID" (max 25). Verified against the live schema 2026-11-25.</summary>
internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("tblProject");
        builder.HasKey(e => e.Id).HasName("tblProject$PrimaryKey");

        builder.Property(e => e.Id).HasColumnName("ID").HasMaxLength(25);
        builder.Property(e => e.Description).HasColumnName("Description").HasMaxLength(255);
        builder.Property(e => e.DateCreated).HasColumnName("DateCreated").IsAccessDateTime().HasDefaultValueSql(ConfigurationExtensions.GetDate);
        builder.Property(e => e.DateStarted).HasColumnName("DateStarted").IsAccessDateTime();
        builder.Property(e => e.DateCompleted).HasColumnName("DateCompleted").IsAccessDateTime();
        builder.Property(e => e.Specifications).HasColumnName("Specifications");
        builder.MapSsmaTimestamp(e => e.RowVersion);
        builder.Ignore(e => e.IsCompleted);
    }
}
