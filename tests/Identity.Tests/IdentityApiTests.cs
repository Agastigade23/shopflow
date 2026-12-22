using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Identity.Application.Contracts;

namespace Identity.Tests;

[CollectionDefinition("Identity API")]
public sealed class IdentityApiCollection : ICollectionFixture<IdentityApiFixture>
{
}

[Collection("Identity API")]
public sealed class IdentityApiTests(IdentityApiFixture fixture)
{
    private readonly HttpClient _client = fixture.Factory.CreateClient();

    [Fact]
    public async Task RegistrationRejectsShortPasswordsAndDuplicateEmails()
    {
        var shortPassword = await _client.PostAsJsonAsync(
            "/auth/register",
            new RegisterRequest
            {
                Name = "Test User",
                Email = $"short-{Guid.NewGuid():N}@example.test",
                Password = "short",
            });

        Assert.Equal(HttpStatusCode.BadRequest, shortPassword.StatusCode);

        var email = $"user-{Guid.NewGuid():N}@example.test";
        var request = new RegisterRequest
        {
            Name = "Test User",
            Email = email,
            Password = "correct-horse-battery",
        };
        var created = await _client.PostAsJsonAsync("/auth/register", request);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);

        var duplicate = await _client.PostAsJsonAsync(
            "/auth/register",
            request with { Email = email.ToUpperInvariant() });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task LoginProfileAndRefreshRotationWorkEndToEnd()
    {
        var request = new RegisterRequest
        {
            Name = "Refresh User",
            Email = $"refresh-{Guid.NewGuid():N}@example.test",
            Password = "correct-horse-battery",
        };
        var registration = await _client.PostAsJsonAsync("/auth/register", request);
        registration.EnsureSuccessStatusCode();
        var credentials = await registration.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(credentials);

        var invalidLogin = await _client.PostAsJsonAsync(
            "/auth/login",
            new LoginRequest { Email = request.Email, Password = "not-the-password" });
        Assert.Equal(HttpStatusCode.Unauthorized, invalidLogin.StatusCode);

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", credentials.AccessToken);
        var profile = await _client.GetFromJsonAsync<UserResponse>("/auth/me");
        Assert.Equal(credentials.User.Id, profile?.Id);

        var refresh = await _client.PostAsJsonAsync(
            "/auth/refresh",
            new RefreshRequest { RefreshToken = credentials.RefreshToken });
        refresh.EnsureSuccessStatusCode();
        var replacement = await refresh.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.NotNull(replacement);
        Assert.NotEqual(credentials.RefreshToken, replacement.RefreshToken);

        var replay = await _client.PostAsJsonAsync(
            "/auth/refresh",
            new RefreshRequest { RefreshToken = credentials.RefreshToken });
        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
    }

    [Fact]
    public async Task OpenIdMetadataPublishesTheVerificationKey()
    {
        var metadata = await _client.GetFromJsonAsync<OpenIdMetadata>(
            "/.well-known/openid-configuration");
        Assert.NotNull(metadata);
        Assert.Equal("https://identity.test", metadata.Issuer);

        var keySet = await _client.GetFromJsonAsync<JsonWebKeySet>(
            "/.well-known/openid-configuration/jwks");
        Assert.NotNull(keySet);
        Assert.Contains(keySet.Keys, key => key.KeyType == "RSA" && key.Algorithm == "RS256");
    }

    private sealed record OpenIdMetadata(string Issuer, string JwksUri);
    private sealed record JsonWebKeySet(IReadOnlyList<JsonWebKey> Keys);
    private sealed record JsonWebKey(
        [property: JsonPropertyName("kty")] string KeyType,
        [property: JsonPropertyName("alg")] string Algorithm);
}
