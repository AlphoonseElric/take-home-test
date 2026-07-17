using Fundo.Application.Common.Exceptions;
using Fundo.Application.Common.Interfaces;
using Fundo.Application.Loans.Dtos;
using Fundo.Application.Loans.Services;
using Fundo.Application.Loans.Validators;
using Fundo.Domain.Loans;
using Fundo.Domain.Loans.Exceptions;
using Fundo.Services.Tests.Unit.Application.TestSupport;
using FluentAssertions;
using Moq;
using Xunit;

namespace Fundo.Services.Tests.Unit.Application.Loans;

public class MakePaymentServiceTests
{
    private static readonly Guid CurrentUserId = Guid.NewGuid();
    private static readonly DateTime FixedNow = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly Mock<ILoanRepository> _loanRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IDateTimeProvider> _dateTimeProvider = new();
    private readonly MakePaymentService _sut;

    public MakePaymentServiceTests()
    {
        _dateTimeProvider.Setup(x => x.UtcNow).Returns(FixedNow);

        _sut = new MakePaymentService(
            new MakePaymentRequestValidator(),
            _loanRepository.Object,
            _unitOfWork.Object,
            new FakeCurrentUserService(CurrentUserId),
            _dateTimeProvider.Object);
    }

    [Fact]
    public async Task MakePaymentAsync_WhenLoanDoesNotExist_ThrowsNotFoundException()
    {
        _loanRepository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Loan?)null);

        var act = () => _sut.MakePaymentAsync(Guid.NewGuid(), new MakePaymentRequest(100m));

        await act.Should().ThrowAsync<NotFoundException>();
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task MakePaymentAsync_WithValidPayment_ReducesBalanceAndRecordsCurrentUserAsPayer()
    {
        var loan = Loan.Create(1500m, "Maria Silva", Guid.NewGuid(), FixedNow);
        _loanRepository
            .Setup(x => x.GetByIdAsync(loan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(loan);

        var result = await _sut.MakePaymentAsync(loan.Id, new MakePaymentRequest(500m));

        result.CurrentBalance.Should().Be(1000m);
        result.Status.Should().Be("active");
        // The payer identity must come from the authenticated user, never from the request body.
        loan.Payments.Single().PerformedByUserId.Should().Be(CurrentUserId);

        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task MakePaymentAsync_ThatPaysOffTheLoan_ReturnsPaidStatus()
    {
        var loan = Loan.Create(1500m, "Maria Silva", Guid.NewGuid(), FixedNow);
        _loanRepository
            .Setup(x => x.GetByIdAsync(loan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(loan);

        var result = await _sut.MakePaymentAsync(loan.Id, new MakePaymentRequest(1500m));

        result.CurrentBalance.Should().Be(0m);
        result.Status.Should().Be("paid");
    }

    [Fact]
    public async Task MakePaymentAsync_ExceedingBalance_ThrowsAndDoesNotSave()
    {
        var loan = Loan.Create(1500m, "Maria Silva", Guid.NewGuid(), FixedNow);
        _loanRepository
            .Setup(x => x.GetByIdAsync(loan.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(loan);

        var act = () => _sut.MakePaymentAsync(loan.Id, new MakePaymentRequest(2000m));

        await act.Should().ThrowAsync<PaymentExceedsBalanceException>();
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
