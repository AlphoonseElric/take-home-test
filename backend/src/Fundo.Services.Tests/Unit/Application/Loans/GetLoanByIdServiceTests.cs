using Fundo.Application.Common.Exceptions;
using Fundo.Application.Common.Interfaces;
using Fundo.Application.Loans.Services;
using Fundo.Domain.Loans;
using FluentAssertions;
using Moq;
using Xunit;

namespace Fundo.Services.Tests.Unit.Application.Loans;

public class GetLoanByIdServiceTests
{
    private readonly Mock<ILoanRepository> _loanRepository = new();
    private readonly GetLoanByIdService _sut;

    public GetLoanByIdServiceTests()
    {
        _sut = new GetLoanByIdService(_loanRepository.Object);
    }

    [Fact]
    public async Task GetByIdAsync_WhenLoanExists_ReturnsMappedDto()
    {
        var loan = Loan.Create(1500m, "Maria Silva", Guid.NewGuid(), DateTime.UtcNow);
        _loanRepository.Setup(x => x.GetByIdAsync(loan.Id, It.IsAny<CancellationToken>())).ReturnsAsync(loan);

        var result = await _sut.GetByIdAsync(loan.Id);

        result.Id.Should().Be(loan.Id);
        result.ApplicantName.Should().Be("Maria Silva");
    }

    [Fact]
    public async Task GetByIdAsync_WhenLoanDoesNotExist_ThrowsNotFoundException()
    {
        _loanRepository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Loan?)null);

        var act = () => _sut.GetByIdAsync(Guid.NewGuid());

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
