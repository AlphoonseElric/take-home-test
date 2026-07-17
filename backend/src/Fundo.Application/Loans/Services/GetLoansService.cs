using Fundo.Application.Common.Interfaces;
using Fundo.Application.Common.Models;
using Fundo.Application.Loans.Dtos;
using Fundo.Application.Loans.Mappings;

namespace Fundo.Application.Loans.Services;

public sealed class GetLoansService : IGetLoansService
{
    private readonly ILoanRepository _loanRepository;

    public GetLoansService(ILoanRepository loanRepository)
    {
        _loanRepository = loanRepository;
    }

    public async Task<PagedResult<LoanDto>> GetAsync(LoanQuery query, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _loanRepository.GetPagedAsync(query, cancellationToken);

        return new PagedResult<LoanDto>(
            items.Select(loan => loan.ToDto()).ToList(),
            query.Page,
            query.PageSize,
            totalCount);
    }
}
