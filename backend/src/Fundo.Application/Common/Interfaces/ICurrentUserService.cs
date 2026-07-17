namespace Fundo.Application.Common.Interfaces;

/// <summary>
/// Single source of truth for "who is making this request". No service outside
/// this abstraction may inspect HttpContext or ClaimsPrincipal directly.
/// </summary>
public interface ICurrentUserService
{
    bool IsAuthenticated { get; }

    /// <summary>Throws if there is no authenticated user. Reaching this without auth is a bug.</summary>
    Guid UserId { get; }

    /// <summary>Throws if there is no authenticated user.</summary>
    string Email { get; }
}
