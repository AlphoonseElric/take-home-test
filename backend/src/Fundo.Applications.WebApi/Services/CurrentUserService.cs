using System.Security.Claims;
using Fundo.Application.Common.Interfaces;

namespace Fundo.Applications.WebApi.Services;

/// <summary>
/// The only place in the whole solution allowed to read ClaimsPrincipal/HttpContext for
/// identity purposes. Every other layer depends on ICurrentUserService instead.
/// </summary>
public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public bool IsAuthenticated => _httpContextAccessor.HttpContext?.User.Identity?.IsAuthenticated ?? false;

    public Guid UserId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!Guid.TryParse(value, out var userId))
            {
                throw new InvalidOperationException(
                    "There is no authenticated user on the current request. This is a bug: " +
                    "reaching application code that needs UserId requires [Authorize] on the endpoint.");
            }

            return userId;
        }
    }

    public string Email
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Email);
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new InvalidOperationException(
                    "There is no authenticated user on the current request. This is a bug: " +
                    "reaching application code that needs Email requires [Authorize] on the endpoint.");
            }

            return value;
        }
    }
}
