using Fundo.Domain.Loans;
using Fundo.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Infrastructure.Persistence;

public class FundoDbContext : DbContext
{
    public FundoDbContext(DbContextOptions<FundoDbContext> options) : base(options)
    {
    }

    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FundoDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
