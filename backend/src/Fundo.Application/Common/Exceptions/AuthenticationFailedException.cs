namespace Fundo.Application.Common.Exceptions;

/// <summary>
/// Thrown for any login failure (unknown email or wrong password). The message is
/// intentionally generic to avoid user enumeration - see AuthenticationService.
/// </summary>
public sealed class AuthenticationFailedException : Exception
{
    public AuthenticationFailedException() : base("Invalid credentials.")
    {
    }
}
