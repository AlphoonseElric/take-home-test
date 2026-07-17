using Fundo.Application.Common.Interfaces;
using Fundo.Application.Loans.Dtos;
using Fundo.Domain.Loans;
using Microsoft.EntityFrameworkCore;

namespace Fundo.Infrastructure.Persistence.Repositories;

public class LoanRepository : ILoanRepository
{
    private readonly FundoDbContext _context;

    public LoanRepository(FundoDbContext context)
    {
        _context = context;
    }

    public Task<Loan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        // Tracked (not AsNoTracking): callers may mutate and save the returned aggregate
        // (e.g. MakePaymentService). Payments must be included so EF can detect additions
        // to the backing field when the payment is applied.
        _context.Loans
            .Include(l => l.Payments)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

    public async Task<(IReadOnlyList<Loan> Items, int TotalCount)> GetPagedAsync(
        LoanQuery query,
        CancellationToken cancellationToken = default)
    {
        var loans = _context.Loans.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.Status) &&
            Enum.TryParse<LoanStatus>(query.Status, ignoreCase: true, out var status))
        {
            loans = loans.Where(l => l.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.ApplicantName))
        {
            loans = loans.Where(l => EF.Functions.Like(l.ApplicantName, $"%{query.ApplicantName}%"));
        }

        var totalCount = await loans.CountAsync(cancellationToken);

        var items = await loans
            .OrderByDescending(l => l.CreatedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task AddAsync(Loan loan, CancellationToken cancellationToken = default) =>
        await _context.Loans.AddAsync(loan, cancellationToken);

    public void AddPayment(Payment payment) => _context.Add(payment);
}
