using System.Text.Json.Serialization;
using Identity.Infrastructure.Security;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Identity.Api.Endpoints;

public static class OpenIdEndpoints
{
    public static IEndpointRouteBuilder MapOpenIdEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
                "/.well-known/openid-configuration",
                (JwtSigningKeyProvider signingKey) =>
                    TypedResults.Ok(new OpenIdConfiguration(
                        signingKey.Issuer,
                        $"{signingKey.Issuer}/.well-known/openid-configuration/jwks",
                        ["token"],
                        ["public"],
                        ["RS256"])))
            .AllowAnonymous()
            .WithName("OpenIdConfiguration")
            .WithSummary("Get OpenID signing metadata");

        endpoints.MapGet(
                "/.well-known/openid-configuration/jwks",
                (JwtSigningKeyProvider signingKey) =>
                    TypedResults.Ok(new JsonWebKeySetResponse(
                    [
                        new JsonWebKeyResponse(
                            "RSA",
                            "sig",
                            signingKey.VerificationKey.KeyId,
                            "RS256",
                            signingKey.VerificationKey.Modulus,
                            signingKey.VerificationKey.Exponent),
                    ])))
            .AllowAnonymous()
            .WithName("OpenIdSigningKeys")
            .WithSummary("Get public JWT signing keys");

        return endpoints;
    }

    public sealed record OpenIdConfiguration(
        [property: JsonPropertyName("issuer")] string Issuer,
        [property: JsonPropertyName("jwks_uri")] string JwksUri,
        [property: JsonPropertyName("response_types_supported")] string[] ResponseTypesSupported,
        [property: JsonPropertyName("subject_types_supported")] string[] SubjectTypesSupported,
        [property: JsonPropertyName("id_token_signing_alg_values_supported")] string[] SigningAlgorithms);

    public sealed record JsonWebKeySetResponse(
        [property: JsonPropertyName("keys")] IReadOnlyList<JsonWebKeyResponse> Keys);

    public sealed record JsonWebKeyResponse(
        [property: JsonPropertyName("kty")] string KeyType,
        [property: JsonPropertyName("use")] string Use,
        [property: JsonPropertyName("kid")] string KeyId,
        [property: JsonPropertyName("alg")] string Algorithm,
        [property: JsonPropertyName("n")] string Modulus,
        [property: JsonPropertyName("e")] string Exponent);
}
