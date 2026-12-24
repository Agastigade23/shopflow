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

Notification email and SMS delivery are dummy implementations. The worker logs
deterministic example recipients and messages when the corresponding
`Notifications:Dummy` channel is enabled. No real email or SMS is sent.

For live Brevo testing, set `NOTIFICATIONS_PROVIDER=Brevo` and provide
`BREVO_API_KEY`, `BREVO_SENDER_EMAIL`, and `BREVO_RECIPIENT_EMAIL`. The email
endpoint defaults to `https://api.brevo.com/v3/smtp/email`. Set
`BREVO_SMS_ENABLED=true`, `BREVO_RECIPIENT_SMS`, and optionally
`BREVO_SMS_ENDPOINT` to enable transactional SMS through Brevo. API keys and
other secrets should be supplied through the environment, not committed.

Requirements: Docker Desktop, Node.js/npm, the .NET 10 SDK, and Chromium installed
for Playwright. Install/update browser binaries with
`npx playwright install chromium` from `src/web/shopflow-web`.

The .NET integration tests separately cover duplicate order-event idempotency,
failed charges, and retryable notification delivery. Service consumers use
MassTransit retry and RabbitMQ's error queues for poison messages. The Compose
E2E flow verifies payment success/failure; it does not stop RabbitMQ or inject
poison messages.
