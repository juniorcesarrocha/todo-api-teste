using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using TodoApi.Infrastructure;
using TodoApi.IntegrationTests.Fakes;

namespace TodoApi.IntegrationTests;

/// <summary>
/// Sobe a API em memória usando um banco SQLite in-memory isolado por fábrica.
/// O relógio da API é <see cref="Clock"/>: fica parado em <see cref="StartTime"/> até um teste avançá-lo.
/// </summary>
public sealed class TodoApiFactory : WebApplicationFactory<Program>
{
    /// <summary>Instante inicial do relógio de cada fábrica (UTC).</summary>
    public static readonly DateTimeOffset StartTime = new(2026, 11, 2, 12, 0, 0, TimeSpan.Zero);

    private readonly string _connectionString = $"Data Source=todo-tests-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
    private readonly SqliteConnection _keepAliveConnection;

    public TodoApiFactory()
    {
        // O banco in-memory só existe enquanto houver uma conexão aberta.
        _keepAliveConnection = new SqliteConnection(_connectionString);
        _keepAliveConnection.Open();
    }

    /// <summary>Relógio usado pela API; os testes controlam o tempo por aqui.</summary>
    public ManualTimeProvider Clock { get; } = new(StartTime);

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting($"ConnectionStrings:{DependencyInjection.ConnectionStringName}", _connectionString);
        // Limite alto para que os testes que compartilham a fábrica não sejam barrados pelo rate limiting.
        builder.UseSetting("RateLimiting:PermitLimit", "100000");
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(Clock));
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        host.Services.MigrateDatabaseAsync().GetAwaiter().GetResult();
        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _keepAliveConnection.Dispose();
        }
    }
}
