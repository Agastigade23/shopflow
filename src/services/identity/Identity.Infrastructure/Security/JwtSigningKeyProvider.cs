using System.Security.Claims;
using System.Security.Cryptography;
using Identity.Application.Abstractions;
using Identity.Domain.Entities;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;

namespace Identity.Infrastructure.Security;

public sealed class JwtSigningKeyProvider : IAccessTokenIssuer, IDisposable
{
    private readonly RSA _rsa;
    private readonly RsaSecurityKey _securityKey;

    public JwtSigningKeyProvider(
        string issuer,
        string audience,
        string? privateKeyPath,
        bool isDevelopment)
    {
        if (string.IsNullOrWhiteSpace(issuer) || string.IsNullOrWhiteSpace(audience))
        {
            throw new InvalidOperationException("JWT issuer and audience are required.");
        }

        Issuer = issuer.TrimEnd('/');
        Audience = audience;
        _rsa = RSA.Create();

        if (!string.IsNullOrWhiteSpace(privateKeyPath))
        {
            _rsa.ImportFromPem(File.ReadAllText(privateKeyPath));
            if (_rsa.ExportParameters(includePrivateParameters: true).D is null)
            {
                throw new InvalidOperationException("The configured JWT PEM must contain a private key.");
            }
        }
        else if (isDevelopment)
        {
            _rsa.KeySize = 2048;
        }
        else
        {
            throw new InvalidOperationException(
                "Jwt:SigningKeyPath must point to a private PEM key outside Development.");
        }

        var parameters = _rsa.ExportParameters(includePrivateParameters: false);
        KeyId = Base64UrlEncoder.Encode(SHA256.HashData(_rsa.ExportSubjectPublicKeyInfo()));
        _securityKey = new RsaSecurityKey(_rsa) { KeyId = KeyId };
        VerificationKey = new SigningKey(
            KeyId,
            Base64UrlEncoder.Encode(parameters.Modulus!),
            Base64UrlEncoder.Encode(parameters.Exponent!));
    }

    public string Issuer { get; }
    public string Audience { get; }
    public string KeyId { get; }
    public SigningKey VerificationKey { get; }

    public SigningKey GetVerificationKey() => VerificationKey;

    public IssuedAccessToken Issue(User user, DateTimeOffset now, TimeSpan lifetime)
    {
        var expiresAt = now.Add(lifetime);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Name, user.Name),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
        };
        if (!string.IsNullOrWhiteSpace(user.PhoneNumber))
            claims = [.. claims, new Claim("phone_number", user.PhoneNumber)];
        var token = new JwtSecurityToken(
            Issuer,
            Audience,
            claims,
            now.UtcDateTime,
            expiresAt.UtcDateTime,
            new SigningCredentials(_securityKey, SecurityAlgorithms.RsaSha256));

        return new IssuedAccessToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public TokenValidationParameters CreateValidationParameters() =>
        new()
        {
            ValidateIssuer = true,
            ValidIssuer = Issuer,
            ValidateAudience = true,
            ValidAudience = Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            RequireSignedTokens = true,
            IssuerSigningKey = _securityKey,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            NameClaimType = JwtRegisteredClaimNames.Name,
            ClockSkew = TimeSpan.FromSeconds(30),
        };

    public void Dispose() => _rsa.Dispose();
}
