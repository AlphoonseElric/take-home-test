using Fundo.Domain.Common;

namespace Fundo.Domain.Loans.Exceptions;

public sealed class LoanAlreadyPaidException : DomainException
{
    public LoanAlreadyPaidException(Guid loanId)
        : base($"Loan '{loanId}' is already paid off and cannot receive further payments.")
    {
    }
}
