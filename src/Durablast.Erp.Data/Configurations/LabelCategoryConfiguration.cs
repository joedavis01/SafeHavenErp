using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Durablast.Erp.Data.Configurations;

/// <summary>tblLabelCategory (no rowversion). Verified against the live schema 2026-11-25.</summary>
internal sealed class LabelCategoryConfiguration : IEntityTypeConfiguration<LabelCategory>
{
    public void Configure(EntityTypeBuilder<LabelCategory> builder)
    {
        builder.ToTable("tblLabelCategory");
        builder.HasKey(e => e.Id).HasName("tblLabelCategory$PrimaryKey");

        builder.Property(e => e.Id).HasColumnName("Id");
        builder.Property(e => e.Name).HasColumnName("LabelCategory").HasMaxLength(25);
        builder.Property(e => e.Comments).HasColumnName("Comments").HasMaxLength(255);

        builder.HasIndex(e => e.Id, "tblLabelCategory$Id"); // duplicates the PK; dropped post-cutover
    }
}
