using System.ComponentModel.DataAnnotations;

namespace Identity.Application.Contracts;

public sealed record UpdatePhoneRequest
{
    [RegularExpression(@"^\+[1-9]\d{7,14}$")]
    public string? PhoneNumber { get; init; }
}
