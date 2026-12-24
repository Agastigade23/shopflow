# ShopFlow Request, RabbitMQ, and Messaging Workflow

This document explains the normal ShopFlow happy-path and the main asynchronous failure paths. The trace starts in Angular and ends with the browser's order status polling.

```text
Angular login
-> YARP gateway
-> Identity API
-> JWT/session
-> Angular catalog/cart
-> YARP gateway
-> Order API
-> PostgreSQL + EF outbox
-> RabbitMQ OrderCreated
-> Payment consumer
-> RabbitMQ PaymentCompleted/PaymentFailed
-> Order consumers
-> RabbitMQ OrderStatusChanged
-> Notification consumers
-> Angular polling
```

Useful local RabbitMQ Management address:

```text
http://localhost:15672
```

Default Compose credentials are normally `shopflow` / `shopflow_dev_only`.

## 1. Login page

### 1.1 Angular form

[LoginComponent.submit](../src/web/shopflow-web/src/app/features/auth/login.component.ts) checks:

1. The form is valid.
2. A submission is not already in progress.
3. Invalid fields are marked as touched.
4. `submitting` is set to `true`.
5. `AuthApiService.login(...)` is called.
6. After success, Angular navigates to the requested URL or `/products`.

The login form contains email and password fields.

### 1.2 Angular HTTP call

[AuthApiService.login](../src/web/shopflow-web/src/app/features/auth/auth-api.service.ts) sends:

```ts
this.http.post<AuthResponse>(
  this.config.identityUrl('identity/auth/login'),
  request
)
```

Runtime [config.json](../src/web/shopflow-web/public/assets/config.json) normally uses:

```text
http://127.0.0.1:8080/api
```

Combined with `identity/auth/login`, the browser request is:

```text
POST http://127.0.0.1:8080/api/identity/auth/login
```

[RuntimeConfigService.identityUrl](../src/web/shopflow-web/src/app/core/runtime-config.service.ts) joins the base URL and relative path.

### 1.3 Gateway receives login

Gateway startup in [Program.cs](../src/gateway/ShopFlow.Gateway/Program.cs):

- loads YARP reverse-proxy configuration,
- enables CORS,
- validates JWT configuration,
- enables authentication and authorization,
- enables rate limiting,
- maps `app.MapReverseProxy()`.

The `identity-login` route in [appsettings.json](../src/gateway/ShopFlow.Gateway/appsettings.json):

- matches `POST /api/identity/auth/login`,
- selects the `identity` cluster,
- removes `/api/identity`,
- forwards `/auth/login`.

The destination is the Docker service `identity:8080`, as configured in the YARP cluster.

The gateway also creates or accepts `X-Correlation-ID` and adds it to downstream requests, responses, and logging scope.

### 1.4 Identity endpoint

The forwarded request reaches [AuthEndpoints.Login](../src/services/identity/Identity.Api/Endpoints/AuthEndpoints.cs):

```text
POST /auth/login
-> IIdentityService.LoginAsync
-> 200 OK (AuthResponse)
```

The [IdentityService.LoginAsync](../src/services/identity/Identity.Application/Services/IdentityService.cs) method:

1. trims and uppercases the email,
2. finds the user through `IIdentityRepository`,
3. verifies the password,
4. creates a refresh token,
5. stores the refresh token,
6. creates the auth response,
7. issues an access JWT,
8. returns the access token, refresh token, and user.

Identity startup in [Identity API Program.cs](../src/services/identity/Identity.Api/Program.cs):

- reads access/refresh lifetimes,
- creates the signing-key provider,
- registers `IIdentityService`,
- configures JWT bearer authentication,
- maps auth and health endpoints.

### 1.5 Browser stores session

[AuthApiService.login](../src/web/shopflow-web/src/app/features/auth/auth-api.service.ts) uses RxJS `tap(...)` to call [AuthSession.startSession](../src/web/shopflow-web/src/app/core/auth-session.service.ts).

It stores in browser `sessionStorage`:

- access token,
- user ID,
- name,
- email.

### 1.6 Subsequent protected requests

[authInterceptor](../src/web/shopflow-web/src/app/core/auth.interceptor.ts):

- skips login and register URLs,
- reads `AuthSession.token()`,
- clones protected requests,
- adds `Authorization: Bearer <token>`.

On a non-authentication 401, it clears the session and redirects to login.

## 2. Browse Catalog

### 2.1 Angular request

[CatalogApiService.list](../src/web/shopflow-web/src/app/features/products/catalog-api.service.ts) normally calls:

```text
GET http://127.0.0.1:8080/api/catalog/products
```

Search/category filters become query parameters.

### 2.2 Gateway routing

The `catalog-read` route:

- matches `/api/catalog/{**catch-all}`,
- allows GET,
- removes `/api/catalog`,
- forwards to the Catalog cluster.

Example:

```text
/api/catalog/products
-> /products
```

Catalog write routes require authentication.

Catalog is not connected to RabbitMQ in the normal login/browse/checkout HTTP trace.

## 3. Add products to cart

[CartStore](../src/web/shopflow-web/src/app/features/cart/cart.store.ts) is browser-side state:

- `add(...)` adds or increments a line,
- `setQuantity(...)` changes/removes quantity,
- `remove(...)` removes a line,
- `clear()` empties the cart.

The cart does not call a backend at this stage.

## 4. Place order

### 4.1 Checkout request

[CheckoutComponent.placeOrder](../src/web/shopflow-web/src/app/features/orders/checkout.component.ts):

1. rejects invalid forms or an empty cart,
2. maps cart items to `{ productId, quantity }`,
3. combines items with shipping address,
4. calls `OrdersApiService.create(request)`.

### 4.2 Angular API call

[OrdersApiService.create](../src/web/shopflow-web/src/app/features/orders/orders-api.service.ts) sends:

```text
POST http://127.0.0.1:8080/api/orders
Authorization: Bearer <access-token>
Content-Type: application/json
```

The auth interceptor adds the bearer token.

### 4.3 Gateway routing

The `orders` route:

- matches `/api/orders/{**catch-all}`,
- requires `Authenticated`,
- removes `/api`,
- forwards to the Order cluster.

Examples:

```text
/api/orders       -> /orders
/api/orders/{id}  -> /orders/{id}
```

The gateway validates the JWT using Identity as the authority.

### 4.4 Order endpoint

[OrderEndpoints.CreateOrder](../src/services/order/Order.Api/Endpoints/OrderEndpoints.cs):

1. receives the request,
2. extracts the claims principal,
3. extracts user ID from `sub`,
4. returns unauthorized if absent,
5. calls `IOrderService.CreateAsync`,
6. returns `201 Created`.

### 4.5 Order application workflow

[OrderService.CreateAsync](../src/services/order/Order.Application/Services/OrderService.cs):

1. validates item count,
2. rejects duplicate product lines,
3. retrieves Catalog products,
4. maps products by ID,
5. validates product existence, stock, and currency consistency,
6. validates shipping address,
7. creates the domain `Order`,
8. adds it to the repository,
9. creates `OrderCreated`,
10. calls `IOrderEventPublisher.PublishOrderCreatedAsync`,
11. saves database changes,
12. maps the HTTP response.

Order validates current prices/catalog data through an HTTP Catalog call, not by sharing Catalog's database.

### 4.6 `OrderCreated` contract

[OrderCreated](../src/building-blocks/ShopFlow.Contracts/OrderCreated.cs) contains:

- `OrderId`,
- `UserId`,
- `Total`,
- `Currency`,
- `Items`,
- plus `EventId`, `CorrelationId`, `OccurredAt`, and `Version` inherited from [IntegrationEvent](../src/building-blocks/ShopFlow.Contracts/IntegrationEvent.cs).

## 5. EF outbox and RabbitMQ

[Order infrastructure dependency injection](../src/services/order/Order.Infrastructure/DependencyInjection.cs) configures:

- Payment result consumers,
- PostgreSQL EF outbox,
- bus outbox,
- receive-endpoint EF outbox,
- exponential retries.

The intended publish flow is:

1. add the order to `OrderDbContext`,
2. publish `OrderCreated` to the EF outbox,
3. call `SaveChangesAsync`,
4. commit order and outbox message,
5. the outbox dispatcher sends to RabbitMQ,
6. mark the outbox message delivered.

If RabbitMQ is down:

- the order HTTP write should still commit,
- an outbox message should remain in PostgreSQL,
- the dispatcher should retry after RabbitMQ recovers.

The repository broker-recovery test has previously timed out, so this behavior should be verified rather than assumed.

RabbitMQ [docker-compose.yml](../docker-compose.yml) configuration:

- host `rabbitmq`,
- port 5672,
- virtual host `/`,
- Compose credentials.

Provider selection and RabbitMQ connection are in [ShopFlowMessagingExtensions](../src/building-blocks/ShopFlow.BuildingBlocks/Messaging/ShopFlowMessagingExtensions.cs).

MassTransit calls `ConfigureEndpoints(context)`, creating exchanges/queues based on registered consumers.

## 6. Payment consumer

### 6.1 Bus startup

[Payment infrastructure dependency injection](../src/services/payment/Payment.Infrastructure/DependencyInjection.cs):

- registers `OrderCreatedConsumer`,
- adds PostgreSQL EF outbox,
- enables bus/outbox,
- adds receive-endpoint retry.

RabbitMQ delivers `OrderCreated` to the queue for [OrderCreatedConsumer](../src/services/payment/Payment.Infrastructure/Messaging/OrderCreatedConsumer.cs).

### 6.2 Consumer method

[OrderCreatedConsumer.Consume](../src/services/payment/Payment.Infrastructure/Messaging/OrderCreatedConsumer.cs):

1. reads `context.Message`,
2. calls `IPaymentProcessor.ProcessAsync`,
3. returns if duplicate,
4. publishes `PaymentCompleted` or `PaymentFailed`,
5. saves payment/outbox changes,
6. logs the result.

The [PaymentProcessor](../src/services/payment/Payment.Application/Services/PaymentProcessor.cs):

- rejects a total less than or equal to zero,
- checks idempotency,
- calls `IPaymentGateway.ChargeAsync`,
- creates a completed or failed domain transaction,
- adds it to the repository.

[SimulatedPaymentGateway](../src/services/payment/Payment.Infrastructure/Gateway/SimulatedPaymentGateway.cs) checks:

- processing delay,
- configured decline threshold,
- random failure rate,
- otherwise approval.

Payment has no normal browser public API. It is primarily hosted for MassTransit and health checks.

### 6.3 Outbound event

The consumer uses `IPublishEndpoint`:

- success -> `PaymentCompleted`,
- failure -> `PaymentFailed`.

## 7. Order payment-result consumers

### Completion

[PaymentCompletedConsumer.Consume](../src/services/order/Order.Infrastructure/Messaging/PaymentCompletedConsumer.cs):

1. loads the order by `OrderId`,
2. faults if the order is missing,
3. calls `TryCompletePayment`,
4. publishes `OrderStatusChanged`,
5. saves order changes.

### Failure

[PaymentFailedConsumer.Consume](../src/services/order/Order.Infrastructure/Messaging/PaymentFailedConsumer.cs):

1. loads the order,
2. for retryable failure, calls `TryMarkProcessing`,
3. otherwise calls `TryFailPayment`,
4. publishes `OrderStatusChanged`,
5. saves changes.

Duplicate result events should be rejected or ignored by domain transition checks.

## 8. Notification worker

[Notification.Worker Program.cs](../src/services/notification/Notification.Worker/Program.cs) uses `Host.CreateApplicationBuilder`, not a public HTTP API.

[Notification infrastructure dependency injection](../src/services/notification/Notification.Infrastructure/DependencyInjection.cs) registers consumers for:

- `OrderCreated`,
- `PaymentCompleted`,
- `PaymentFailed`,
- `OrderStatusChanged`.

Notification:

- composes notification text,
- checks processed-event deduplication,
- sends/logs the notification,
- marks the event processed.

Consumer names must remain unique because MassTransit derives queue names from them.

## 9. Angular final status

Checkout navigates to `/orders/{id}` in [CheckoutComponent.placeOrder](../src/web/shopflow-web/src/app/features/orders/checkout.component.ts).

[OrderDetailComponent](../src/web/shopflow-web/src/app/features/orders/order-detail.component.ts):

- reads route ID,
- starts a timer every 2.5 seconds,
- calls `OrdersApiService.get(id)`,
- updates the order signal,
- stops when status is terminal.

This is HTTP polling, not RabbitMQ or SignalR push.

[OrdersApiService.get](../src/web/shopflow-web/src/app/features/orders/orders-api.service.ts) sends:

```text
GET /api/orders/{id}
Authorization: Bearer <token>
```

The gateway forwards it to Order API, and the browser waits for `Completed` or `Failed`.

## 10. RabbitMQ tracing

Open:

```text
http://localhost:15672
```

Follow this sequence:

1. register/login,
2. open RabbitMQ **Queues**,
3. place an order,
4. inspect consumer queues and ready/unacked counters,
5. open **Exchanges**,
6. inspect event exchanges,
7. open **Bindings**,
8. inspect exchange-to-queue routing.

Useful Compose logs:

```powershell
docker compose logs -f rabbitmq order payment notification
docker compose logs -f order
docker compose logs -f payment
docker compose logs -f notification
```

Useful correlation values:

- browser request `X-Correlation-ID`,
- gateway logging scope,
- integration event `CorrelationId`,
- RabbitMQ headers/properties,
- payment/outbox/payment DB `OrderId`.

RabbitMQ UI meanings:

- **Exchanges**: publish destinations,
- **Queues**: consumer destinations,
- **Bindings**: exchange-to-queue routing,
- **Ready**: waiting for a consumer,
- **Unacked**: delivered but not acknowledged,
- **Consumers**: live consumer connections.

## 11. Failure workflows

### Successful payment

```text
OrderCreated
-> Payment
-> PaymentCompleted
-> Order -> Completed
-> OrderStatusChanged
-> Notification
-> Angular sees Completed
```

### Declined payment

```text
OrderCreated
-> simulated decline
-> PaymentFailed
-> Order -> Failed
-> OrderStatusChanged
-> Notification
-> Angular sees Failed
```

### Duplicate event

```text
second OrderCreated
-> PaymentProcessor checks existing OrderId
-> duplicate ignored or returns null
-> no second payment should be created
```

The database unique index on `OrderId` is an additional safeguard.

### Poison message

Poison-message processing depends on MassTransit:

1. message reaches consumer,
2. retry policy runs,
3. repeated fault,
4. final fault/error behavior should move or expose the message through an error queue.

This repository has a known failing poison/DLQ test, so verify names and bindings in RabbitMQ Management instead of assuming `_error` exists.

### Broker down

Expected behavior:

- published outbox remains in PostgreSQL,
- no immediate broker delivery,
- after broker recovery, outbox dispatcher retries,
- consumer receives the event.

The known broker-recovery test timeout means fixture/container restart or MassTransit reconnect/outbox behavior needs investigation.

## 12. Fast diagnosis checklist

If login works but protected calls fail:

1. inspect browser `sessionStorage`,
2. inspect `Authorization: Bearer` in browser DevTools,
3. inspect gateway authority/audience,
4. inspect gateway logs,
5. distinguish 401 from 503.

If order creation succeeds but status never changes:

1. check Order logs,
2. check RabbitMQ `OrderCreated`,
3. check Payment queue consumers,
4. check Payment logs/database,
5. check `PaymentCompleted/Failed`,
6. check Order payment-result consumer logs,
7. check Order database status.

If RabbitMQ UI shows no queues:

- verify a consumer started,
- verify host/port/credentials,
- inspect `docker compose logs`,
- inspect startup health,
- verify provider is `RabbitMq`,
- inspect MassTransit endpoint configuration.

If a queue has messages but unacked grows:

- a consumer may be throwing,
- a scope/provider may be disposed,
- retry policy may be stuck,
- database dependencies may be unavailable,
- inspect consumer logs and RabbitMQ unacked count.

If a queue has ready messages and no active consumers:

- Payment/Notification container may be stopped,
- credentials may be invalid,
- virtual host or queue binding may differ,
- service startup may have failed.

No browser call should go directly to Payment or Notification; they are broker-driven in this architecture. Trace HTTP for order creation and RabbitMQ for the asynchronous chain.
