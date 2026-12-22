using System.ComponentModel.DataAnnotations;

namespace Identity.Application.Contracts;

/// <summary>A single-use refresh token to exchange for a new token pair.</summary>
public sealed record RefreshRequest
{
    [Required, StringLength(128, MinimumLength = 32)]
    public required string RefreshToken { get; init; }
}
