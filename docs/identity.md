# Identity Service

The Identity API owns the `identity` PostgreSQL database and exposes registration, login,
refresh-token rotation, and the authenticated user profile. Through the gateway, endpoints
are under `/api/identity/auth/`; the API container listens on port 8080.

## Local development

`docker compose up -d --build` starts the API after PostgreSQL is healthy. In Development,
the API applies EF migrations at startup and creates an ephemeral RSA signing key. Tokens
issued before an API restart become invalid. Register through the Angular UI or call
`POST http://localhost:8080/api/identity/auth/register`.

Refresh tokens are persisted as hashes and rotated on use; replaying a replaced token is
rejected. The API publishes OpenID signing metadata and a public JWKS for gateway JWT
validation.

## Configuration and migrations

The Compose stack uses `JWT_AUTHORITY` as both the gateway authority and token issuer, and
uses `JWT_AUDIENCE` for token validation. Keep them consistent. The local `JWT_SIGNING_KEY_PATH`
is blank to select the Development-only ephemeral key.

Outside Development, supply `Jwt:SigningKeyPath` as the path to a mounted RSA private-key
PEM file. Do not commit the key. Run migrations as a deployment step rather than relying
on API startup:

```powershell
$env:ConnectionStrings__IdentityDb = "<identity database connection string>"
dotnet tool restore
dotnet tool run dotnet-ef migrations bundle --project src\services\identity\Identity.Infrastructure\Identity.Infrastructure.csproj --startup-project src\services\identity\Identity.Infrastructure\Identity.Infrastructure.csproj --context IdentityDbContext
```

Apply the generated bundle from the deployment environment before starting the new API
version. The EF command uses the repository-local `dotnet-ef` tool.
