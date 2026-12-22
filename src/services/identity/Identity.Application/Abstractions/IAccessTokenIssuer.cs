using Identity.Domain.Entities;

namespace Identity.Application.Abstractions;

public interface IAccessTokenIssuer
{
    IssuedAccessToken Issue(User user, DateTimeOffset now, TimeSpan lifetime);

    SigningKey GetVerificationKey();
}

public sealed record IssuedAccessToken(string Token, DateTimeOffset ExpiresAt);

public sealed record SigningKey(string KeyId, string Modulus, string Exponent);
