using Fundo.Domain.Common;

namespace Fundo.Domain.Loans.Exceptions;

public sealed class PaymentExceedsBalanceException : DomainException
{
    public PaymentExceedsBalanceException(decimal amount, decimal currentBalance)
        : base($"Payment of {amount} exceeds the current balance of {currentBalance}.")
    {
    }
}
