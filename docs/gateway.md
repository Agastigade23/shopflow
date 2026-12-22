# API gateway

The YARP gateway listens on port 8080 in Docker and forwards `/api/identity/**`,
`/api/catalog/**`, and `/api/orders/**` to the corresponding service on port 8080.
Each route removes its public API prefix before forwarding.

Public routes are identity `POST /auth/register`, identity `POST /auth/login`,
identity `POST /auth/refresh`, and catalog `GET` requests. Catalog mutations and all
order routes require a JWT. Configure `Jwt:Authority` and
`Jwt:Audience` to match the issuer and audience used by Identity.Service. The authority
must expose OIDC discovery metadata and its signing keys. HTTPS metadata is disabled in
the local Compose example only.

Allowed browser origins and the per-IP fixed-window limit are configurable under
`Cors:AllowedOrigins` and `RateLimiting`. The gateway forwards a validated
`X-Correlation-ID` (or generates one) and returns it in the response. `/health/live`
and `/health/ready` report gateway health.

Identity and Catalog are connected through the gateway. Order requests return 503 until
Order.Service is added to Compose.
