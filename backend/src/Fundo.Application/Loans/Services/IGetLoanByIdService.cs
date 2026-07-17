using Fundo.Application.Loans.Dtos;

namespace Fundo.Application.Loans.Services;

public interface IGetLoanByIdService
{
    /// <exception cref="Fundo.Application.Common.Exceptions.NotFoundException" />
    Task<LoanDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
