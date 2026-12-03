using Forge.Data.Graphs;
using Forge.Data.Logs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Forge.Data;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddStorage(this IServiceCollection services, PostgresConfig postgres,
        ClickHouseConfig clickhouse, string jobsDirectory) =>
        services
            .AddDbContextFactory<AppDbContext>(o => o.UseNpgsql(postgres.ConnectionString))
            .AddSingleton(new ClickHouseLogReader(clickhouse.ConnectionString, clickhouse.Table))
            .AddSingleton(new GraphCatalog(Path.Combine(AppContext.BaseDirectory, jobsDirectory)));
}
