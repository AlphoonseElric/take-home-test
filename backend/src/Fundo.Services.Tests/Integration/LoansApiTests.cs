using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Fundo.Application.Auth.Dtos;
using Fundo.Application.Common.Models;
using Fundo.Application.Loans.Dtos;
using Fundo.Applications.WebApi.Models;
using FluentAssertions;
using Xunit;

namespace Fundo.Services.Tests.Integration;

[Collection("Fundo API")]
public class LoansApiTests : IAsyncLifetime
{
    private readonly HttpClient _client;

    public LoansApiTests(FundoApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        var loginResponse = await _client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest("admin@fundo.com", FundoApiFactory.DefaultPassword));
        var auth = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Data!.AccessToken);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task CreateLoan_ThenPayItOff_TracksBalanceAndStatusThroughTheFullLifecycle()
    {
        var createResponse = await _client.PostAsJsonAsync(
            "/loans",
            new CreateLoanRequest(3000m, "Integration Test User"));

        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        createResponse.Headers.Location.Should().NotBeNull();

        var createdBody = await createResponse.Content.ReadFromJsonAsync<ApiResponse<LoanDto>>();
        createdBody.Should().NotBeNull();
        createdBody!.Code.Should().Be("CREATED");
        var created = createdBody.Data;
        created.Should().NotBeNull();
        created!.Amount.Should().Be(3000m);
        created.CurrentBalance.Should().Be(3000m);
        created.Status.Should().Be("active");

        var getResponse = await _client.GetAsync($"/loans/{created.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var partialPaymentResponse = await _client.PostAsJsonAsync(
            $"/loans/{created.Id}/payment",
            new MakePaymentRequest(1000m));
        partialPaymentResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var afterPartialPayment = (await partialPaymentResponse.Content.ReadFromJsonAsync<ApiResponse<LoanDto>>())!.Data;
        afterPartialPayment!.CurrentBalance.Should().Be(2000m);
        afterPartialPayment.Status.Should().Be("active");

        var finalPaymentResponse = await _client.PostAsJsonAsync(
            $"/loans/{created.Id}/payment",
            new MakePaymentRequest(2000m));
        finalPaymentResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var afterFinalPayment = (await finalPaymentResponse.Content.ReadFromJsonAsync<ApiResponse<LoanDto>>())!.Data;
        afterFinalPayment!.CurrentBalance.Should().Be(0m);
        afterFinalPayment.Status.Should().Be("paid");

        var rejectedPaymentResponse = await _client.PostAsJsonAsync(
            $"/loans/{created.Id}/payment",
            new MakePaymentRequest(1m));
        rejectedPaymentResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task MakePayment_ExceedingBalance_ReturnsBadRequestAndLeavesBalanceUnchanged()
    {
        var createResponse = await _client.PostAsJsonAsync(
            "/loans",
            new CreateLoanRequest(500m, "Overpay Test User"));
        var created = (await createResponse.Content.ReadFromJsonAsync<ApiResponse<LoanDto>>())!.Data;

        var overpayResponse = await _client.PostAsJsonAsync(
            $"/loans/{created!.Id}/payment",
            new MakePaymentRequest(500.01m));

        overpayResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var getResponse = await _client.GetAsync($"/loans/{created.Id}");
        var loan = (await getResponse.Content.ReadFromJsonAsync<ApiResponse<LoanDto>>())!.Data;
        loan!.CurrentBalance.Should().Be(500m);
    }

    [Fact]
    public async Task CreateLoan_WithInvalidPayload_ReturnsBadRequestWithFieldErrors()
    {
        var response = await _client.PostAsJsonAsync(
            "/loans",
            new CreateLoanRequest(0m, ""));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object?>>();
        body.Should().NotBeNull();
        body!.Code.Should().Be("VALIDATION_ERROR");
        body.Errors.Should().ContainKey("Amount");
        body.Errors.Should().ContainKey("ApplicantName");
    }

    [Fact]
    public async Task GetLoanById_WhenLoanDoesNotExist_ReturnsNotFound()
    {
        var response = await _client.GetAsync($"/loans/{Guid.NewGuid()}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetLoans_ReturnsPagedShapeIncludingSeedData()
    {
        var response = await _client.GetAsync("/loans?page=1&pageSize=5");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = (await response.Content.ReadFromJsonAsync<ApiResponse<PagedResult<LoanDto>>>())!.Data;
        page.Should().NotBeNull();
        page!.Page.Should().Be(1);
        page.PageSize.Should().Be(5);
        page.Items.Should().HaveCount(5);
        page.TotalCount.Should().BeGreaterThanOrEqualTo(10, "the seed data alone provides 10 loans");
    }
}
