using Fundo.Domain.Loans;
using Fundo.Domain.Loans.Exceptions;
using FluentAssertions;
using Xunit;

namespace Fundo.Services.Tests.Unit.Domain;

public class LoanTests
{
    private static readonly Guid CreatedByUserId = Guid.NewGuid();
    private static readonly DateTime UtcNow = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_WithValidData_SetsBalanceEqualToAmountAndStatusActive()
    {
        var loan = Loan.Create(1500m, "Maria Silva", CreatedByUserId, UtcNow);

        loan.Amount.Should().Be(1500m);
        loan.CurrentBalance.Should().Be(1500m);
        loan.ApplicantName.Should().Be("Maria Silva");
        loan.Status.Should().Be(LoanStatus.Active);
        loan.CreatedByUserId.Should().Be(CreatedByUserId);
        loan.CreatedAtUtc.Should().Be(UtcNow);
        loan.Payments.Should().BeEmpty();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void Create_WithNonPositiveAmount_Throws(decimal amount)
    {
        var act = () => Loan.Create(amount, "Maria Silva", CreatedByUserId, UtcNow);

        act.Should().Throw<InvalidLoanAmountException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithMissingApplicantName_Throws(string? applicantName)
    {
        var act = () => Loan.Create(1000m, applicantName!, CreatedByUserId, UtcNow);

        act.Should().Throw<InvalidApplicantNameException>();
    }

    [Fact]
    public void Create_WithApplicantNameLongerThan200Characters_Throws()
    {
        var tooLong = new string('a', 201);

        var act = () => Loan.Create(1000m, tooLong, CreatedByUserId, UtcNow);

        act.Should().Throw<InvalidApplicantNameException>();
    }

    [Fact]
    public void ApplyPayment_WithPartialAmount_ReducesBalanceAndStaysActive()
    {
        var loan = Loan.Create(1500m, "Maria Silva", CreatedByUserId, UtcNow);
        var payerId = Guid.NewGuid();

        loan.ApplyPayment(500m, payerId, UtcNow);

        loan.CurrentBalance.Should().Be(1000m);
        loan.Status.Should().Be(LoanStatus.Active);
        loan.Payments.Should().ContainSingle();
        loan.Payments.Single().Amount.Should().Be(500m);
        loan.Payments.Single().PerformedByUserId.Should().Be(payerId);
    }

    [Fact]
    public void ApplyPayment_ThatExactlyCoversBalance_MarksLoanAsPaid()
    {
        var loan = Loan.Create(1500m, "Maria Silva", CreatedByUserId, UtcNow);

        loan.ApplyPayment(1500m, Guid.NewGuid(), UtcNow);

        loan.CurrentBalance.Should().Be(0m);
        loan.Status.Should().Be(LoanStatus.Paid);
    }

    [Fact]
    public void ApplyPayment_AccumulatesMultiplePaymentsUntilPaidOff()
    {
        var loan = Loan.Create(1500m, "Maria Silva", CreatedByUserId, UtcNow);

        loan.ApplyPayment(500m, Guid.NewGuid(), UtcNow);
        loan.ApplyPayment(1000m, Guid.NewGuid(), UtcNow);

        loan.CurrentBalance.Should().Be(0m);
        loan.Status.Should().Be(LoanStatus.Paid);
        loan.Payments.Should().HaveCount(2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.01)]
    public void ApplyPayment_WithNonPositiveAmount_Throws(decimal amount)
    {
        var loan = Loan.Create(1500m, "Maria Silva", CreatedByUserId, UtcNow);

        var act = () => loan.ApplyPayment(amount, Guid.NewGuid(), UtcNow);

        act.Should().Throw<InvalidPaymentAmountException>();
    }

    [Fact]
    public void ApplyPayment_ExceedingCurrentBalance_Throws()
    {
        var loan = Loan.Create(1500m, "Maria Silva", CreatedByUserId, UtcNow);

        var act = () => loan.ApplyPayment(1500.01m, Guid.NewGuid(), UtcNow);

        act.Should().Throw<PaymentExceedsBalanceException>();
        loan.CurrentBalance.Should().Be(1500m, "a rejected payment must not mutate the balance");
    }

    [Fact]
    public void ApplyPayment_OnAlreadyPaidLoan_Throws()
    {
        var loan = Loan.Create(1500m, "Maria Silva", CreatedByUserId, UtcNow);
        loan.ApplyPayment(1500m, Guid.NewGuid(), UtcNow);

        var act = () => loan.ApplyPayment(1m, Guid.NewGuid(), UtcNow);

        act.Should().Throw<LoanAlreadyPaidException>();
    }
}
