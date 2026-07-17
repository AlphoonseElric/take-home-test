using Fundo.Application.Common.Interfaces;
using Fundo.Infrastructure.Persistence;
using Fundo.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;
using Xunit;

namespace Fundo.Services.Tests.Integration;

/// <summary>
/// Boots the real WebApi host against a real SQL Server (via Testcontainers), applies
/// migrations and seed data, and exposes a valid seed-user password for tests to log in
/// with. EF InMemory is deliberately not used: it doesn't enforce the constraints or
/// rowversion concurrency behavior this test suite needs to validate (see plan-backend.md).
/// </summary>
public class FundoApiFactory : WebApplicationFactory<Fundo.Applications.WebApi.Startup>, IAsyncLifetime
{
    public const string DefaultPassword = "IntegrationTest_Passw0rd!";

    private readonly MsSqlContainer _sqlContainer =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:FundoDb"] = _sqlContainer.GetConnectionString(),
                ["Jwt:Key"] = "integration-test-signing-key-at-least-32-characters-long",
                ["Jwt:Issuer"] = "Fundo.LoanManagement",
                ["Jwt:Audience"] = "Fundo.LoanManagement.Clients",
                ["Jwt:ExpiryMinutes"] = "60",
                ["Cors:AllowedOrigins:0"] = "http://localhost:4200",
                ["Seed:DefaultPassword"] = DefaultPassword,
                // The whole suite shares one TestServer "client", so the per-IP login rate
                // limit (5/min, see appsettings.json) would otherwise trip across unrelated
                // tests. Rate limiting itself isn't what's under test here.
                ["IpRateLimiting:EnableEndpointRateLimiting"] = "false",
            });
        });
    }

    public async Task InitializeAsync()
    {
        await _sqlContainer.StartAsync();

        // WebApplicationFactory<Startup> never runs Program.Main, so the migrate+seed step
        // that lives there for the real app has to be triggered explicitly here.
        using var scope = Services.CreateScope();
        var provider = scope.ServiceProvider;
        await DatabaseSeeder.SeedAsync(
            provider.GetRequiredService<FundoDbContext>(),
            provider.GetRequiredService<IPasswordHasher>(),
            provider.GetRequiredService<IDateTimeProvider>(),
            DefaultPassword);
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _sqlContainer.DisposeAsync();
    }
}
