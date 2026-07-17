using Fundo.Domain.Loans.Exceptions;

namespace Fundo.Domain.Loans;

public class Loan
{
    private readonly List<Payment> _payments = new();

    public Guid Id { get; private set; }
    public decimal Amount { get; private set; }
    public decimal CurrentBalance { get; private set; }
    public string ApplicantName { get; private set; } = string.Empty;
    public LoanStatus Status { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    public IReadOnlyCollection<Payment> Payments => _payments.AsReadOnly();

    private Loan()
    {
    }

    public static Loan Create(decimal amount, string applicantName, Guid createdByUserId, DateTime utcNow)
    {
        if (amount <= 0)
        {
            throw new InvalidLoanAmountException(amount);
        }

        if (string.IsNullOrWhiteSpace(applicantName))
        {
            throw new InvalidApplicantNameException("name is required");
        }

        if (applicantName.Length > 200)
        {
            throw new InvalidApplicantNameException("name must be at most 200 characters");
        }

        return new Loan
        {
            Id = Guid.NewGuid(),
            Amount = amount,
            CurrentBalance = amount,
            ApplicantName = applicantName.Trim(),
            Status = LoanStatus.Active,
            CreatedByUserId = createdByUserId,
            CreatedAtUtc = utcNow,
        };
    }

    public void ApplyPayment(decimal amount, Guid performedByUserId, DateTime utcNow)
    {
        if (amount <= 0)
        {
            throw new InvalidPaymentAmountException(amount);
        }

        if (Status == LoanStatus.Paid)
        {
            throw new LoanAlreadyPaidException(Id);
        }

        if (amount > CurrentBalance)
        {
            throw new PaymentExceedsBalanceException(amount, CurrentBalance);
        }

        CurrentBalance -= amount;
        _payments.Add(Payment.Create(Id, amount, performedByUserId, utcNow));

        if (CurrentBalance == 0)
        {
            Status = LoanStatus.Paid;
        }
    }
}
