using Fundo.Domain.Common;

namespace Fundo.Domain.Loans.Exceptions;

public sealed class InvalidPaymentAmountException : DomainException
{
    public InvalidPaymentAmountException(decimal amount)
        : base($"Payment amount must be greater than zero. Received: {amount}.")
    {
    }
}
