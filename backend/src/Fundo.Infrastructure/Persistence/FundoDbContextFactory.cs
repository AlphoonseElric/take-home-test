using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Fundo.Infrastructure.Persistence;

/// <summary>
/// Used only by `dotnet ef` design-time commands (migrations add/update), so the CLI doesn't
/// need to boot the full WebApi host just to scaffold a migration. Never used at runtime -
/// the real DbContext is registered by DependencyInjection.AddInfrastructure.
/// </summary>
public class FundoDbContextFactory : IDesignTimeDbContextFactory<FundoDbContext>
{
    public FundoDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__FundoDb")
            ?? "Server=localhost,1433;Database=FundoDb;User Id=sa;Password=Design_Time_Only!;TrustServerCertificate=True;";

        var optionsBuilder = new DbContextOptionsBuilder<FundoDbContext>();
        optionsBuilder.UseSqlServer(connectionString);

        return new FundoDbContext(optionsBuilder.Options);
    }
}
