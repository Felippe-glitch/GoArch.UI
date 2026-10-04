using Cassandra;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

using GoArchUI.Core.Infra;
using GoArchUI.Core.Infra.Settings;

namespace GoArchUI.Core.IoC.Config.Database;

public static class DatabaseConfig
{
    public static IServiceCollection AddPostgreSqlContext(this IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        PostgreSqlSettings psqlSettings = new();
        configuration.GetSection("Databases:PostgreSql").Bind(psqlSettings);

        if (string.IsNullOrWhiteSpace(psqlSettings.Host))
            throw new Exception("Host not provided");

        services.AddSingleton(psqlSettings);

        services.AddDbContext<GoArchUIDbContext>(options =>
        {
            options.UseNpgsql(psqlSettings.ConnectionString);

            if (environment.IsDevelopment())
                options.EnableSensitiveDataLogging().EnableDetailedErrors();
        });

        return services;
    }

    public static IServiceCollection AddCassandra(this IServiceCollection services, IConfiguration configuration)
    {
        CassandraSettings cassandraSettings = new();
        configuration.GetSection("Databases:Cassandra").Bind(cassandraSettings);

        if (cassandraSettings.ContactPoints.Length == 0)
            throw new Exception("Cassandra contact points not provided");

        if (string.IsNullOrWhiteSpace(cassandraSettings.LocalDatacenter))
            throw new Exception("Cassandra local datacenter not provided");

        if (string.IsNullOrWhiteSpace(cassandraSettings.Keyspace))
            throw new Exception("Cassandra keyspace not provided");

        services.AddSingleton(cassandraSettings);

        services.AddSingleton(_ =>
        {
            Builder builder = Cluster.Builder()
                .AddContactPoints(cassandraSettings.ContactPoints)
                .WithPort(cassandraSettings.Port)
                .WithLoadBalancingPolicy(new DefaultLoadBalancingPolicy(cassandraSettings.LocalDatacenter))
                .WithDefaultKeyspace(cassandraSettings.Keyspace);

            if (!string.IsNullOrWhiteSpace(cassandraSettings.Username))
                builder.WithCredentials(cassandraSettings.Username, cassandraSettings.Password);

            return builder.Build();
        });
        services.AddSingleton<ICluster>(provider => provider.GetRequiredService<Cluster>());

        // The driver's session is thread-safe and meant to live for the whole app (one per keyspace).
        // Creates the keyspace on first connect (SimpleStrategy, RF 1), mirroring MigrateDatabaseAsync for Postgres.
        services.AddSingleton<ISession>(provider =>
            provider.GetRequiredService<Cluster>().ConnectAndCreateDefaultKeyspaceIfNotExists());

        return services;
    }

    public static async Task MigrateDatabaseAsync(this IServiceProvider provider, CancellationToken cancellationToken = default)
    {
        using IServiceScope scope = provider.CreateScope();
        GoArchUIDbContext dbContext = scope.ServiceProvider.GetRequiredService<GoArchUIDbContext>();

        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
