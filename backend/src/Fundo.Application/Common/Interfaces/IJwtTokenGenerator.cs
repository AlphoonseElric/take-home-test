using Fundo.Domain.Users;

namespace Fundo.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    AuthToken GenerateToken(User user);
}

public sealed record AuthToken(string AccessToken, DateTime ExpiresAtUtc);
