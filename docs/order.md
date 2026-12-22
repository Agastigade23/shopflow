# Order Service

Order owns its PostgreSQL database and serves the order API through the gateway at
`/api/orders`. It requires an authenticated user, uses the JWT `sub` claim as the
owner ID, and scopes every read to that user.

## Order creation

`POST /api/orders` accepts product IDs, quantities, and a shipping address. The
service reads current product names, prices, currencies, images, and stock from
Catalog through the internal gateway URL. Client-supplied prices are never
accepted. It snapshots those values and persists the order with `Pending` status.
Requests with unavailable products or mixed currencies are rejected; insufficient
stock returns `409 Conflict`. Stock is checked at creation time but not reserved.

The order and its `OrderCreated` message are saved atomically with the MassTransit
EF Core bus outbox. Payment result consumers use the EF inbox/outbox, retry
transient failures, and apply terminal payment states idempotently. A retryable
payment failure moves the order to `Processing`; final results move it to
`Completed` or `Failed` and publish `OrderStatusChanged`.

The shared `OrderCreated` item product identifier is a string to match Catalog's
slug-based IDs.

## Run and verify

Start the local stack with `docker compose up -d --build`. Order listens on
container port `8080`, is exposed locally at `http://localhost:8083`, and is routed
through the gateway at `http://localhost:8080/api/orders`. The service applies its
EF migration on startup in Development. OpenAPI is available at
`http://localhost:8083/openapi/v1.json`; example calls are in
`src/services/order/Order.Api/Order.Api.http`.

Run integration tests with `dotnet test tests/Order.Tests/Order.Tests.csproj`.
Tests require Docker and use PostgreSQL and RabbitMQ Testcontainers.

Until Payment.Service is implemented, newly placed orders remain `Pending`.
