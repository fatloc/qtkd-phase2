using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using QTKD.Api.Data;

namespace QTKD.Tests.Integration;

public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(PostgresApiFixture.ConnectionVariable)))
        {
            Skip = $"Set {PostgresApiFixture.ConnectionVariable} to enable PostgreSQL integration tests.";
        }
    }
}

public sealed class PostgresApiFixture : IAsyncLifetime
{
    public const string ConnectionVariable = "QTKD_TEST_POSTGRES";

    private readonly string databaseName = $"qtkd_test_{Guid.NewGuid():N}";
    private string? adminConnectionString;
    private TestApiFactory? factory;
    private bool databaseCreated;

    public string SalesToken { get; } = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    public async Task InitializeAsync()
    {
        var configuration = Environment.GetEnvironmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(configuration))
        {
            return;
        }

        var connection = new NpgsqlConnectionStringBuilder(configuration)
        {
            Pooling = false,
            Timeout = 10,
            CommandTimeout = 30
        };
        adminConnectionString = connection.ConnectionString;
        await ExecuteAdminCommandAsync($"""CREATE DATABASE "{databaseName}" """);
        databaseCreated = true;

        try
        {
            connection.Database = databaseName;
            factory = new TestApiFactory(connection.ConnectionString, SalesToken);
            await using var scope = Factory.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<QtkdDbContext>().Database.MigrateAsync();
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public HttpClient CreateClient() => Factory.CreateClient();

    public async Task<T> QueryAsync<T>(Func<QtkdDbContext, Task<T>> query)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<QtkdDbContext>());
    }

    public async Task DisposeAsync()
    {
        try
        {
            if (factory is not null)
            {
                await factory.DisposeAsync();
                factory = null;
            }
        }
        finally
        {
            if (databaseCreated)
            {
                await ExecuteAdminCommandAsync($"""DROP DATABASE "{databaseName}" """);
                databaseCreated = false;
            }
        }
    }

    private TestApiFactory Factory => factory ?? throw new InvalidOperationException("The PostgreSQL test database was not initialized.");

    private async Task ExecuteAdminCommandAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(adminConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    private sealed class TestApiFactory(string connectionString, string salesToken) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:QtkdDatabase"] = connectionString,
                    ["Qtkd:SalesToken"] = salesToken
                }));
        }
    }
}
