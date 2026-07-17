using Fundo.Application.Common.Models;
using Fundo.Application.Loans.Dtos;

namespace Fundo.Application.Loans.Services;

public interface IGetLoansService
{
    Task<PagedResult<LoanDto>> GetAsync(LoanQuery query, CancellationToken cancellationToken = default);
}
