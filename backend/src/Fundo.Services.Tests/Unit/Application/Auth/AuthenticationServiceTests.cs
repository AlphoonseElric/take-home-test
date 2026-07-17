using Fundo.Application.Auth.Dtos;
using Fundo.Application.Auth.Services;
using Fundo.Application.Auth.Validators;
using Fundo.Application.Common.Exceptions;
using Fundo.Application.Common.Interfaces;
using Fundo.Domain.Users;
using FluentAssertions;
using Moq;
using Xunit;

namespace Fundo.Services.Tests.Unit.Application.Auth;

public class AuthenticationServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<IJwtTokenGenerator> _jwtTokenGenerator = new();
    private readonly AuthenticationService _sut;

    public AuthenticationServiceTests()
    {
        _sut = new AuthenticationService(
            new LoginRequestValidator(),
            _userRepository.Object,
            _passwordHasher.Object,
            _jwtTokenGenerator.Object);
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsToken()
    {
        var user = User.Create("admin@fundo.com", "hashed-password", DateTime.UtcNow);
        _userRepository.Setup(x => x.GetByEmailAsync("admin@fundo.com", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _passwordHasher.Setup(x => x.Verify("secret", "hashed-password")).Returns(true);
        var expiry = DateTime.UtcNow.AddHours(1);
        _jwtTokenGenerator.Setup(x => x.GenerateToken(user)).Returns(new AuthToken("jwt-token", expiry));

        var result = await _sut.LoginAsync(new LoginRequest("admin@fundo.com", "secret"));

        result.AccessToken.Should().Be("jwt-token");
        result.ExpiresAtUtc.Should().Be(expiry);
        result.Email.Should().Be("admin@fundo.com");
    }

    [Fact]
    public async Task LoginAsync_WithUnknownEmail_ThrowsGenericFailure_AndStillPaysHashingCost()
    {
        _userRepository
            .Setup(x => x.GetByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        var act = () => _sut.LoginAsync(new LoginRequest("unknown@fundo.com", "secret"));

        await act.Should().ThrowAsync<AuthenticationFailedException>();
        // Timing-safety: a nonexistent user must still pay the hashing cost, so an attacker
        // can't distinguish "unknown email" from "wrong password" by response time.
        _passwordHasher.Verify(x => x.Hash(It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ThrowsGenericFailure()
    {
        var user = User.Create("admin@fundo.com", "hashed-password", DateTime.UtcNow);
        _userRepository.Setup(x => x.GetByEmailAsync("admin@fundo.com", It.IsAny<CancellationToken>())).ReturnsAsync(user);
        _passwordHasher.Setup(x => x.Verify("wrong", "hashed-password")).Returns(false);

        var act = () => _sut.LoginAsync(new LoginRequest("admin@fundo.com", "wrong"));

        await act.Should().ThrowAsync<AuthenticationFailedException>();
    }

    [Theory]
    [InlineData("not-an-email", "secret")]
    [InlineData("admin@fundo.com", "")]
    public async Task LoginAsync_WithInvalidRequestShape_ThrowsValidationException(string email, string password)
    {
        var act = () => _sut.LoginAsync(new LoginRequest(email, password));

        await act.Should().ThrowAsync<FluentValidation.ValidationException>();
    }
}
