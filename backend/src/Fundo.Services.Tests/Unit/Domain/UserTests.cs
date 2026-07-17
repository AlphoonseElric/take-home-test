using Fundo.Domain.Users;
using FluentAssertions;
using Xunit;

namespace Fundo.Services.Tests.Unit.Domain;

public class UserTests
{
    private static readonly DateTime UtcNow = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_NormalizesEmailToLowercaseAndTrims()
    {
        var user = User.Create("  Admin@Fundo.com  ", "hashed-password", UtcNow);

        user.Email.Should().Be("admin@fundo.com");
        user.PasswordHash.Should().Be("hashed-password");
        user.CreatedAtUtc.Should().Be(UtcNow);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithMissingEmail_Throws(string? email)
    {
        var act = () => User.Create(email!, "hashed-password", UtcNow);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithMissingPasswordHash_Throws(string? passwordHash)
    {
        var act = () => User.Create("admin@fundo.com", passwordHash!, UtcNow);

        act.Should().Throw<ArgumentException>();
    }
}
