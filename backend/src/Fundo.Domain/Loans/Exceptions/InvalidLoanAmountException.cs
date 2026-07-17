using Fundo.Domain.Common;

namespace Fundo.Domain.Loans.Exceptions;

public sealed class InvalidLoanAmountException : DomainException
{
    public InvalidLoanAmountException(decimal amount)
        : base($"Loan amount must be greater than zero. Received: {amount}.")
    {
    }
}
