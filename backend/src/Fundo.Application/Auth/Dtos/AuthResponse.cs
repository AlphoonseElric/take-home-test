namespace Fundo.Application.Auth.Dtos;

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, string Email);
