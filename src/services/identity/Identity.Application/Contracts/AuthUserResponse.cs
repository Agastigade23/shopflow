namespace Identity.Application.Contracts;

/// <summary>Public account details returned by the Identity API.</summary>
public sealed record AuthUserResponse(Guid Id, string Name, string Email, string Username, string? PhoneNumber = null);
