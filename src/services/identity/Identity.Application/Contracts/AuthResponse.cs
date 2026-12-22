namespace Identity.Application.Contracts;

/// <summary>Access and refresh credentials issued for an authenticated account.</summary>
public sealed record AuthResponse(
    AuthUserResponse User,
    string AccessToken,
    string TokenType,
    string RefreshToken,
    int ExpiresIn,
    DateTimeOffset RefreshTokenExpiresAt);
