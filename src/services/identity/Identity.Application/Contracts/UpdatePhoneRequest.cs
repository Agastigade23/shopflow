using System.ComponentModel.DataAnnotations;

namespace Identity.Application.Contracts;

/// <summary>Profile information editable for the authenticated account.</summary>
public sealed record UpdateProfileRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public required string Name { get; init; }

    [RegularExpression(@"^[a-zA-Z0-9_.-]+$"), StringLength(50, MinimumLength = 3)]
    public required string Username { get; init; }

    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    [RegularExpression(@"^\+[1-9]\d{7,14}$")]
    public string? PhoneNumber { get; init; }
}
