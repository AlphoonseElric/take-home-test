using FluentValidation;
using Fundo.Application.Auth.Dtos;
using Fundo.Application.Common.Exceptions;
using Fundo.Application.Common.Interfaces;

namespace Fundo.Application.Auth.Services;

public sealed class AuthenticationService : IAuthenticationService
{
    // Only used to burn roughly the same CPU time as a real password check when the
    // email doesn't exist, so login response time doesn't reveal which emails are registered.
    private const string TimingSafeguardPassword = "not-a-real-password-used-only-for-timing";

    private readonly IValidator<LoginRequest> _validator;
    private readonly IUserRepository _userRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;

    public AuthenticationService(
        IValidator<LoginRequest> validator,
        IUserRepository userRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator)
    {
        _validator = validator;
        _userRepository = userRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (user is null)
        {
            _passwordHasher.Hash(TimingSafeguardPassword);
            throw new AuthenticationFailedException();
        }

        if (!_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new AuthenticationFailedException();
        }

        var token = _jwtTokenGenerator.GenerateToken(user);
        return new AuthResponse(token.AccessToken, token.ExpiresAtUtc, user.Email);
    }
}
