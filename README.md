# ShopFlow

ShopFlow is a learning e-commerce system planned as an Angular application and a set of .NET microservices.

## Status

Phases 1 to 4 and the Identity, Catalog, Order, Payment, and Notification services in Phase 5 are implemented. Remaining verification work includes two RabbitMQ integration tests: Order outbox delivery after broker restart and Payment poison-message error routing. See `.github/agents/microservices.agent.md` for the phased build plan.

## Prerequisites

- .NET 10 SDK
- Node.js LTS and Angular CLI
- Docker Desktop

Additional tools are needed for cloud infrastructure and deployment.

## Run the web app

```powershell
Set-Location src\web\shopflow-web
npm ci
npm start
```

Start the local stack, then open `http://localhost:4200` and register an account with a password of at least 8 characters. Authentication, catalog, and orders use their APIs through the gateway. Orders remain `Pending` until Payment.Service is implemented. API contracts are in `docs/api-contracts/`.

To build the frontend container:

```powershell
docker build -t shopflow-web src\web\shopflow-web
docker run --rm -p 8088:8080 shopflow-web
```

Open `http://localhost:8088` when running the frontend container alongside the gateway.
Runtime API URLs are configured in `src/web/shopflow-web/public/assets/config.json`; change these for a different host or environment.

## Shared .NET foundations

Build and test the shared contracts and building blocks:

```powershell
dotnet build ShopFlow.sln
dotnet test ShopFlow.sln
```

See [docs/messaging.md](docs/messaging.md) for messaging provider configuration.

## Local infrastructure

Start PostgreSQL, Redis, RabbitMQ, Identity, Catalog, Order, Payment, Notification, and the gateway:

```powershell
Copy-Item .env.example .env
docker compose up -d --build
docker compose ps
```

PostgreSQL initializes separate `identity`, `catalog`, `orders`, and `payments` databases.
Gateway health is at `http://localhost:8080/health/ready`; Identity is also exposed at
`http://localhost:8081` for local diagnostics. RabbitMQ management UI is at
`http://localhost:15672`. Catalog, Order, and Payment are also exposed at
`http://localhost:8082`, `http://localhost:8083`, and `http://localhost:8084`; their gateway routes are under
`http://localhost:8080/api/catalog` and `http://localhost:8080/api/orders`.
Ports are bound to localhost.
Credentials in `.env.example` are for local development only. Stop the containers with
`docker compose down`; named volumes preserve data.

See [docs/identity.md](docs/identity.md) for Identity configuration and endpoints.
See [docs/catalog.md](docs/catalog.md) for Catalog configuration and caching.
See [docs/order.md](docs/order.md) for order creation and payment-event handling.
Run the end-to-end checkout flow with `.\scripts\e2e.ps1`; see [docs/e2e.md](docs/e2e.md).
