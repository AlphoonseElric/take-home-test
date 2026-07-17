using Fundo.Application.Auth.Dtos;

namespace Fundo.Application.Auth.Services;

public interface IAuthenticationService
{
    /// <exception cref="Fundo.Application.Common.Exceptions.AuthenticationFailedException" />
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}
