using Fundo.Application.Common.Exceptions;
using Fundo.Application.Common.Interfaces;
using Fundo.Application.Loans.Dtos;
using Fundo.Application.Loans.Mappings;

namespace Fundo.Application.Loans.Services;

public sealed class GetLoanByIdService : IGetLoanByIdService
{
    private readonly ILoanRepository _loanRepository;

    public GetLoanByIdService(ILoanRepository loanRepository)
    {
        _loanRepository = loanRepository;
    }

    public async Task<LoanDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var loan = await _loanRepository.GetByIdAsync(id, cancellationToken)
            ?? throw NotFoundException.ForEntity("Loan", id);

        return loan.ToDto();
    }
}
