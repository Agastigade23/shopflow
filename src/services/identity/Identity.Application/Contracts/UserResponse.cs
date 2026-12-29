namespace Identity.Application.Contracts;

/// <summary>Account profile returned to its authenticated owner.</summary>
public sealed record UserResponse(
    Guid Id,
    string Name,
    string Email,
    string Username,
    string? PhoneNumber = null);
