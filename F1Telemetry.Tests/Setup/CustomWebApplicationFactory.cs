using F1Telemetry.API.Services;
using F1Telemetry.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;

namespace F1Telemetry.Tests.Setup;

// IAsyncLifetime permite que o xUnit execute código assíncrono antes e depois dos testes
public class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Configura o contêiner do PostgreSQL (mesma versão do docker-compose e DatabaseFixture)
    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("f1telemetry_integration")
        .WithUsername("test_qa")
        .WithPassword("test_password")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // 1. Substitui o DbContext para apontar para o contêiner efêmero do Docker
            services.RemoveAll<DbContextOptions<F1TelemetryDbContext>>();
            services.AddDbContext<F1TelemetryDbContext>(options =>
            {
                options.UseNpgsql(_dbContainer.GetConnectionString());
            });

            // 2. Remove o consumidor do RabbitMQ para não depender de broker externo nos testes HTTP
            var consumerDescriptor = services.FirstOrDefault(
                d => d.ServiceType == typeof(IHostedService) &&
                     d.ImplementationType == typeof(LapTimeConsumerService));
            if (consumerDescriptor != null)
            {
                services.Remove(consumerDescriptor);
            }

            // 3. Substitui o Redis por cache distribuído em memória para isolar os testes de integração HTTP
            services.RemoveAll<IDistributedCache>();
            services.AddDistributedMemoryCache();
        });
    }

    // Roda ANTES de todos os testes começarem
    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();
    }

    // Roda DEPOIS que todos os testes terminarem (Destrói o banco)
    public new async Task DisposeAsync()
    {
        await _dbContainer.StopAsync();
    }
}
