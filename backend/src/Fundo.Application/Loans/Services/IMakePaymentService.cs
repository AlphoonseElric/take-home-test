using Fundo.Application.Loans.Dtos;

namespace Fundo.Application.Loans.Services;

public interface IMakePaymentService
{
    /// <exception cref="Fundo.Application.Common.Exceptions.NotFoundException" />
    /// <exception cref="Fundo.Domain.Common.DomainException" />
    /// <exception cref="Fundo.Application.Common.Exceptions.ConcurrencyConflictException" />
    Task<LoanDto> MakePaymentAsync(Guid loanId, MakePaymentRequest request, CancellationToken cancellationToken = default);
}
