using Fundo.Application.Common.Interfaces;
using Fundo.Application.Loans.Dtos;
using Fundo.Application.Loans.Services;
using Fundo.Domain.Loans;
using FluentAssertions;
using Moq;
using Xunit;

namespace Fundo.Services.Tests.Unit.Application.Loans;

public class GetLoansServiceTests
{
    private readonly Mock<ILoanRepository> _loanRepository = new();
    private readonly GetLoansService _sut;

    public GetLoansServiceTests()
    {
        _sut = new GetLoansService(_loanRepository.Object);
    }

    [Fact]
    public async Task GetAsync_ReturnsPagedResultMappedFromRepository()
    {
        var loans = new[]
        {
            Loan.Create(1500m, "Maria Silva", Guid.NewGuid(), DateTime.UtcNow),
            Loan.Create(2500m, "John Doe", Guid.NewGuid(), DateTime.UtcNow),
        };
        var query = new LoanQuery { Page = 1, PageSize = 20 };
        _loanRepository
            .Setup(x => x.GetPagedAsync(query, It.IsAny<CancellationToken>()))
            .ReturnsAsync((loans, 2));

        var result = await _sut.GetAsync(query);

        result.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(20);
        result.Items.Select(x => x.ApplicantName).Should().BeEquivalentTo("Maria Silva", "John Doe");
    }
}
