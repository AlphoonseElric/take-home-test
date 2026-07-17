namespace Fundo.Domain.Loans;

public class Payment
{
    public Guid Id { get; private set; }
    public Guid LoanId { get; private set; }
    public decimal Amount { get; private set; }
    public Guid PerformedByUserId { get; private set; }
    public DateTime PaidAtUtc { get; private set; }

    private Payment()
    {
    }

    internal static Payment Create(Guid loanId, decimal amount, Guid performedByUserId, DateTime paidAtUtc)
    {
        return new Payment
        {
            Id = Guid.NewGuid(),
            LoanId = loanId,
            Amount = amount,
            PerformedByUserId = performedByUserId,
            PaidAtUtc = paidAtUtc,
        };
    }
}
