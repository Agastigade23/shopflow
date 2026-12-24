using System.ComponentModel.DataAnnotations;

namespace Identity.Application.Contracts;

/// <summary>Credentials and profile details required to create an account.</summary>
public sealed record RegisterRequest
{
    [RegularExpression(@"^\+[1-9]\d{7,14}$")]
    public string? PhoneNumber { get; init; }

    [StringLength(50, MinimumLength = 3), RegularExpression("^[a-zA-Z0-9_.-]+$")]
    public string? Username { get; init; }
    [Required, StringLength(100, MinimumLength = 1)]
    public required string Name { get; init; }

    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    [Required, StringLength(128, MinimumLength = 8)]
    public required string Password { get; init; }
}
