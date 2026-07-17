using Fundo.Application.Loans.Dtos;
using Fundo.Domain.Loans;

namespace Fundo.Application.Common.Interfaces;

public interface ILoanRepository
{
    Task<Loan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Loan> Items, int TotalCount)> GetPagedAsync(
        LoanQuery query,
        CancellationToken cancellationToken = default);

    Task AddAsync(Loan loan, CancellationToken cancellationToken = default);

    /// <summary>
    /// Explicitly tracks a payment just added to an already-tracked (existing) loan as new.
    /// Required because the payment's Id is a real, app-assigned Guid (not the CLR default),
    /// so EF Core's automatic graph-fixup heuristic would otherwise guess "Modified" instead
    /// of "Added" for it and issue a no-op UPDATE against a row that doesn't exist yet.
    /// </summary>
    void AddPayment(Payment payment);
}
