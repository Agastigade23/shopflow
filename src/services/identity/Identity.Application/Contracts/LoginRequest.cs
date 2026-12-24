using System.ComponentModel.DataAnnotations;

namespace Identity.Application.Contracts;

/// <summary>Credentials used to sign in.</summary>
public sealed record LoginRequest
{
    [StringLength(254)]
    public string? Username { get; init; }
    [StringLength(254)]
    public string? Email { get; init; }

    [Required, StringLength(128, MinimumLength = 1)]
    public required string Password { get; init; }
}
