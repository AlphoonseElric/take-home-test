using Fundo.Application.Common.Interfaces;
using Fundo.Application.Loans.Dtos;
using Fundo.Application.Loans.Services;
using Fundo.Application.Loans.Validators;
using Fundo.Domain.Loans;
using Fundo.Services.Tests.Unit.Application.TestSupport;
using FluentAssertions;
using FluentValidation;
using Moq;
using Xunit;

namespace Fundo.Services.Tests.Unit.Application.Loans;

public class CreateLoanServiceTests
{
    private static readonly Guid CurrentUserId = Guid.NewGuid();
    private static readonly DateTime FixedNow = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private readonly Mock<ILoanRepository> _loanRepository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IDateTimeProvider> _dateTimeProvider = new();
    private readonly CreateLoanService _sut;

    public CreateLoanServiceTests()
    {
        _dateTimeProvider.Setup(x => x.UtcNow).Returns(FixedNow);

        _sut = new CreateLoanService(
            new CreateLoanRequestValidator(),
            _loanRepository.Object,
            _unitOfWork.Object,
            new FakeCurrentUserService(CurrentUserId),
            _dateTimeProvider.Object);
    }

    [Fact]
    public async Task CreateAsync_WithValidRequest_PersistsLoanCreatedByTheCurrentUser()
    {
        var request = new CreateLoanRequest(1500m, "Maria Silva");
        Loan? persistedLoan = null;
        _loanRepository
            .Setup(x => x.AddAsync(It.IsAny<Loan>(), It.IsAny<CancellationToken>()))
            .Callback<Loan, CancellationToken>((loan, _) => persistedLoan = loan)
            .Returns(Task.CompletedTask);

        var result = await _sut.CreateAsync(request);

        result.Amount.Should().Be(1500m);
        result.CurrentBalance.Should().Be(1500m);
        result.ApplicantName.Should().Be("Maria Silva");
        result.Status.Should().Be("active");

        persistedLoan.Should().NotBeNull();
        // The audit trail must come from the authenticated identity, never from the request body.
        persistedLoan!.CreatedByUserId.Should().Be(CurrentUserId);

        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(0, "Maria Silva")]
    [InlineData(-10, "Maria Silva")]
    [InlineData(1500, "")]
    public async Task CreateAsync_WithInvalidRequest_ThrowsAndDoesNotPersist(decimal amount, string applicantName)
    {
        var request = new CreateLoanRequest(amount, applicantName);

        var act = () => _sut.CreateAsync(request);

        await act.Should().ThrowAsync<ValidationException>();
        _loanRepository.Verify(x => x.AddAsync(It.IsAny<Loan>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
