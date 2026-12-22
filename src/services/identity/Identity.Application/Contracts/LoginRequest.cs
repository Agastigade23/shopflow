using System.ComponentModel.DataAnnotations;

namespace Identity.Application.Contracts;

/// <summary>Credentials used to sign in.</summary>
public sealed record LoginRequest
{
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    [Required, StringLength(128, MinimumLength = 1)]
    public required string Password { get; init; }
}
