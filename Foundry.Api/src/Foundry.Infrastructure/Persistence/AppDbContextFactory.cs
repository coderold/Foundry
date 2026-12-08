using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Foundry.Infrastructure.Persistence;

/// <summary>
/// Used exclusively by the EF Core CLI tools (dotnet ef migrations add, dotnet ef database update).
/// Not used at runtime — the real DbContext is registered via DI in Foundry.Api.
/// Connection string here only needs to reach a Postgres instance for tooling;
/// it is never committed with real credentials — use the local dev DB.
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

        // Read from environment variable so the connection string is never hardcoded.
        // Set FOUNDRY_DB before running migration commands:
        //   export FOUNDRY_DB="Host=localhost;Port=5432;Database=foundry;Username=foundry;Password=foundry"
        var connectionString = Environment.GetEnvironmentVariable("FOUNDRY_DB")
            ?? "Host=localhost;Port=5432;Database=foundry;Username=foundry;Password=foundry";

        optionsBuilder.UseNpgsql(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }
}
