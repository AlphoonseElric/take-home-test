using Fundo.Application.Loans.Dtos;

namespace Fundo.Application.Loans.Services;

public interface ICreateLoanService
{
    Task<LoanDto> CreateAsync(CreateLoanRequest request, CancellationToken cancellationToken = default);
}
