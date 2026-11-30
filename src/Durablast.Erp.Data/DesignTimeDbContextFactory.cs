using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Durablast.Erp.Data;

/// <summary>
/// Used only by `dotnet ef` / Package Manager Console. Adding a migration doesn't connect to any database;
/// commands that do (database update, scaffold) use DURABLAST_ERP_DESIGN_CONNECTION, falling back to a LocalDB
/// dev database. Never point this at production: schema reaches production only through a reviewed script.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<ErpDbContext>
{
    public const string ConnectionEnvironmentVariable = "DURABLAST_ERP_DESIGN_CONNECTION";

    private const string LocalDbFallback =
        @"Server=(localdb)\MSSQLLocalDB;Database=DurablastErp_Dev;Trusted_Connection=True;TrustServerCertificate=True";

    public ErpDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            connectionString = LocalDbFallback;
        }

        var options = new DbContextOptionsBuilder<ErpDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        return new ErpDbContext(options);
    }
}
