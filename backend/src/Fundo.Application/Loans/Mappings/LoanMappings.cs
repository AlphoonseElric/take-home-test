using Fundo.Application.Loans.Dtos;
using Fundo.Domain.Loans;

namespace Fundo.Application.Loans.Mappings;

public static class LoanMappings
{
    public static LoanDto ToDto(this Loan loan) => new(
        loan.Id,
        loan.Amount,
        loan.CurrentBalance,
        loan.ApplicantName,
        loan.Status.ToString().ToLowerInvariant(),
        loan.CreatedAtUtc);
}
