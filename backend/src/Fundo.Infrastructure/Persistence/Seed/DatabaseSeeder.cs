using Fundo.Application.Common.Interfaces;
using Fundo.Domain.Loans;
using Fundo.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Infrastructure.Persistence.Seed;

/// <summary>
/// Idempotent startup seeder. Safe to run on every boot: it only inserts data the first time
/// (checked independently per table, so a partially-seeded database from a previous crash
/// still converges instead of throwing a unique-constraint violation on re-run).
/// </summary>
public static class DatabaseSeeder
{
    private static readonly (decimal Amount, decimal Paid, string ApplicantName)[] SeedLoans =
    {
        (1500m, 1000m, "Maria Silva"),
        (25000m, 6250m, "John Doe"),
        (15000m, 15000m, "Jane Smith"),
        (50000m, 17500m, "Robert Johnson"),
        (8000m, 0m, "Ana Torres"),
        (12000m, 12000m, "Carlos Mendes"),
        (3000m, 1500m, "Laura Gomez"),
        (20000m, 20000m, "Pedro Alvarez"),
        (6500m, 2000m, "Sofia Ramirez"),
        (45000m, 0m, "Diego Fernandez"),
    };

    public static async Task SeedAsync(
        FundoDbContext context,
        IPasswordHasher passwordHasher,
        IDateTimeProvider dateTimeProvider,
        string defaultPassword,
        CancellationToken cancellationToken = default)
    {
        await context.Database.MigrateAsync(cancellationToken);

        var seedUser = await SeedUsersAsync(context, passwordHasher, dateTimeProvider, defaultPassword, cancellationToken);
        await SeedLoansAsync(context, seedUser, dateTimeProvider, cancellationToken);
    }

    private static async Task<User> SeedUsersAsync(
        FundoDbContext context,
        IPasswordHasher passwordHasher,
        IDateTimeProvider dateTimeProvider,
        string defaultPassword,
        CancellationToken cancellationToken)
    {
        var existing = await context.Users.FirstOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var now = dateTimeProvider.UtcNow;
        var admin = User.Create("admin@fundo.com", passwordHasher.Hash(defaultPassword), now);
        var analyst = User.Create("analyst@fundo.com", passwordHasher.Hash(defaultPassword), now);

        context.Users.AddRange(admin, analyst);
        await context.SaveChangesAsync(cancellationToken);

        return admin;
    }

    private static async Task SeedLoansAsync(
        FundoDbContext context,
        User seedUser,
        IDateTimeProvider dateTimeProvider,
        CancellationToken cancellationToken)
    {
        if (await context.Loans.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = dateTimeProvider.UtcNow;

        for (var i = 0; i < SeedLoans.Length; i++)
        {
            var (amount, paid, applicantName) = SeedLoans[i];
            var createdAt = now.AddDays(-i);

            var loan = Loan.Create(amount, applicantName, seedUser.Id, createdAt);
            if (paid > 0)
            {
                loan.ApplyPayment(paid, seedUser.Id, createdAt);
            }

            await context.Loans.AddAsync(loan, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);
    }
}
