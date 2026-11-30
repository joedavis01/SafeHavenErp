using Durablast.Erp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace Durablast.Erp.Data;

/// <summary>
/// The EF Core context over the existing SQL Server database that Access also uses.
/// Always created per user action through IDbContextFactory&lt;ErpDbContext&gt;; never held for the life of a screen.
/// </summary>
public sealed class ErpDbContext(DbContextOptions<ErpDbContext> options) : DbContext(options)
{
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<ItemLocation> ItemLocations => Set<ItemLocation>();
    public DbSet<InventoryCount> InventoryCounts => Set<InventoryCount>();
    public DbSet<ItemSerialNumber> ItemSerialNumbers => Set<ItemSerialNumber>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<BomLine> BomLines => Set<BomLine>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderDetail> OrderDetails => Set<OrderDetail>();
    public DbSet<Vendor> Vendors => Set<Vendor>();
    public DbSet<LabelTemplate> LabelTemplates => Set<LabelTemplate>();
    public DbSet<LabelCategory> LabelCategories => Set<LabelCategory>();
    public DbSet<PdfDocument> PdfDocuments => Set<PdfDocument>();
    public DbSet<AppSetting> AppSettings => Set<AppSetting>();
    public DbSet<ErrorLogEntry> ErrorLog => Set<ErrorLogEntry>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // EF normally creates an index for every foreign key. The live database doesn't have them, and the Baseline
        // must match it exactly, so indexes are only created where a configuration declares one with HasIndex.
        // Missing FK indexes can be added later as normal additive migrations.
        configurationBuilder.Conventions.Remove(typeof(ForeignKeyIndexConvention));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("dbo");

        // One IEntityTypeConfiguration<T> per entity in Configurations\.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ErpDbContext).Assembly);
    }
}
