# Local end-to-end verification

Run `.\scripts\e2e.ps1` from the repository root. It builds and starts the Compose
stack, waits for gateway and service health, then launches the Angular app with
Playwright. The browser tests register a user, load real Catalog products, place
orders through the gateway, and verify one completes and one is declined. The
script also checks that Notification logged both payment outcomes.

The script sets payment failure randomness to zero and the simulated card limit
to USD 100. The Ceramic Pour-over Set exercises success; Studio Headphones exercise
the deterministic decline. These values affect the running local Payment
container when the script is run.

Payment processing is simulated locally. Set `PAYMENT_FAILURE_RATE`,
`PAYMENT_DECLINE_ABOVE_AMOUNT`, and `PAYMENT_PROCESSING_DELAY_MS` to control it;
no external payment provider is called.

For test integration with no external/provider charges, set `PAYMENT_TEST_MODE=true`
and `PAYMENT_TEST_MODE_PROVIDER_FEE=0`. Test mode approves the simulated payment,
logs `provider charge=0` and `provider fee=0`, and does not call an external
payment provider.

Notification uses Brevo for email and Twilio for SMS. Configure the worker before
running the stack. Real messages may be sent and provider charges may apply.
See [notification setup](notification-delivery.md) for database and credential settings.

Requirements: Docker Desktop, Node.js/npm, the .NET 10 SDK, and Chromium installed
for Playwright. Install/update browser binaries with
`npx playwright install chromium` from `src/web/shopflow-web`.

The .NET integration tests separately cover duplicate order-event idempotency,
failed charges, and retryable notification delivery. Service consumers use
MassTransit retry and RabbitMQ's error queues for poison messages. The Compose
E2E flow verifies payment success/failure; it does not stop RabbitMQ or inject
poison messages.
