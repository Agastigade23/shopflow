# Notification delivery

Create a PostgreSQL database named `notifications` using pgAdmin. The worker creates
`notification_deliveries` at startup. Its database user needs permission to create
tables in the database's public schema.

In Visual Studio, open Notification.Worker → Manage User Secrets and merge:

```json
{
  "ConnectionStrings": {
    "NotificationDb": "Host=localhost;Port=5432;Database=notifications;Username=postgres;Password=YOUR_PASSWORD"
  },
  "Brevo": {
    "ApiKey": "YOUR_BREVO_API_KEY",
    "SenderEmail": "YOUR_VERIFIED_SENDER"
  },
  "Twilio": {
    "AccountSid": "YOUR_ACCOUNT_SID",
    "AuthToken": "YOUR_AUTH_TOKEN",
    "FromNumber": "YOUR_SMS_ENABLED_TWILIO_NUMBER",
    "TrialMode": true
  }
}
```

Customers enter their mobile number at registration or checkout. Checkout updates
the profile before placing the order. Sign in again after deployment to obtain a
fresh token. New orders carry the profile contact and shipping address snapshot.
Existing orders without that snapshot cannot be delivered by this flow.

TrialMode uses Twilio's predefined order confirmation template. Set it to false
after upgrading to send custom SMS text. Twilio trial templates cannot include
the order details or shipping address.

For Compose, set the corresponding variables in the local .env file as shown in
.env.example. The database initialization script creates notifications for new
PostgreSQL volumes. For an existing volume, create the database in pgAdmin first.

The worker records each accepted channel delivery by order ID and notification
kind. A retry skips channels already recorded. Payment completion and failure
status events are suppressed because payment events notify the customer.

Inspect records in pgAdmin:

```sql
SELECT * FROM notification_deliveries ORDER BY accepted_at DESC;
```

An accepted SMS can still fail later. Check Twilio Messaging Logs for final
delivery status and the error code. The worker reports synchronous provider
rejections in its exception output. A crash after provider acceptance but before
the database commit can still cause a duplicate on retry.
