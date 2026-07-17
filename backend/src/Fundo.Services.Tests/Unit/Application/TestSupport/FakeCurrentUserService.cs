using Fundo.Application.Common.Interfaces;

namespace Fundo.Services.Tests.Unit.Application.TestSupport;

/// <summary>
/// Stands in for the real HttpContext-backed ICurrentUserService in unit tests, so
/// application services can be exercised without any ASP.NET Core plumbing.
/// </summary>
public sealed class FakeCurrentUserService : ICurrentUserService
{
    public FakeCurrentUserService(Guid userId, string email = "test-user@fundo.com")
    {
        UserId = userId;
        Email = email;
    }

    public bool IsAuthenticated => true;
    public Guid UserId { get; }
    public string Email { get; }
}
