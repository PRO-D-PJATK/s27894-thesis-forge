using Forge.Data;
using Microsoft.EntityFrameworkCore.Design;

namespace Forge.Orchestrator.Configuration;

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
        => AppDbContext.Create(AppConfiguration.LoadUnvalidated().Postgres.ConnectionString);
}
