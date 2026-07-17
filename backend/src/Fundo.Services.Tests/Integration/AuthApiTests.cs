using System.Net;
using System.Net.Http.Json;
using Fundo.Application.Auth.Dtos;
using Fundo.Applications.WebApi.Models;
using FluentAssertions;
using Xunit;

namespace Fundo.Services.Tests.Integration;

[Collection("Fundo API")]
public class AuthApiTests
{
    private readonly HttpClient _client;

    public AuthApiTests(FundoApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Login_WithSeededAdminCredentials_ReturnsToken()
    {
        var response = await _client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest("admin@fundo.com", FundoApiFactory.DefaultPassword));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<AuthResponse>>();
        body.Should().NotBeNull();
        body!.Code.Should().Be("OK");
        body.Message.Should().Be("OK");
        body.Data.Should().NotBeNull();
        body.Data!.AccessToken.Should().NotBeNullOrWhiteSpace();
        body.Data.Email.Should().Be("admin@fundo.com");
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest("admin@fundo.com", "not-the-right-password"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        var body = await response.Content.ReadFromJsonAsync<ApiResponse<object?>>();
        body.Should().NotBeNull();
        body!.Code.Should().Be("AUTHENTICATION_FAILED");
        body.Data.Should().BeNull();
    }

    [Fact]
    public async Task Login_WithUnknownEmail_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest("nobody@fundo.com", "whatever-123"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithMalformedEmail_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest("not-an-email", "whatever-123"));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetLoans_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync("/loans");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
