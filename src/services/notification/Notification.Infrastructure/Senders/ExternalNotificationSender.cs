using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Notification.Application.Abstractions;
using Notification.Domain;
using Notification.Infrastructure.Storage;
using ShopFlow.Contracts;

namespace Notification.Infrastructure.Senders;

public sealed class ExternalNotificationSender(
    IHttpClientFactory clients, IConfiguration config, PostgresNotificationDeliveryStore deliveries,
    OrderNotificationContextStore contexts, ILogger<ExternalNotificationSender> logger) : INotificationSender
{
    public async Task SendAsync(NotificationMessage message, CancellationToken cancellationToken)
    {
        var order = await contexts.GetAsync(message.OrderId, cancellationToken);
        var failures = new List<Exception>();
        try
        {
            await deliveries.DeliverOnceAsync(message, "Email", token => SendEmailAsync(message, order, token), cancellationToken);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested &&
            exception is HttpRequestException or InvalidOperationException)
        {
            failures.Add(exception);
        }

        if (string.IsNullOrWhiteSpace(order.CustomerPhone))
        {
            logger.LogWarning("SMS skipped for order {OrderId}: customer has no phone number.", message.OrderId);
        }
        else
        {
            try
            {
                await deliveries.DeliverOnceAsync(message, "Sms", token => SendSmsAsync(message, order, token), cancellationToken);
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested &&
                exception is HttpRequestException or InvalidOperationException)
            {
                failures.Add(exception);
            }
        }

        if (failures.Count > 0)
            throw new AggregateException("Notification delivery failed.", failures);
    }

    private async Task SendEmailAsync(NotificationMessage message, OrderCreated order, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
        request.Headers.Add("api-key", Required("Brevo:ApiKey"));
        request.Content = JsonContent.Create(new
        {
            sender = new { email = Required("Brevo:SenderEmail"), name = "ShopFlow" },
            to = new[] { new { email = order.CustomerEmail } },
            subject = message.Subject,
            htmlContent = BuildEmail(message, order),
            textContent = BuildText(message, order)
        });
        using var response = await clients.CreateClient().SendAsync(request, cancellationToken);
        await EnsureAcceptedAsync(response, "Brevo email", cancellationToken);
    }

    private async Task SendSmsAsync(NotificationMessage message, OrderCreated order, CancellationToken cancellationToken)
    {
        var sid = Required("Twilio:AccountSid");
        var token = Required("Twilio:AuthToken");
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://api.twilio.com/2010-04-01/Accounts/{sid}/Messages.json");
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{sid}:{token}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        request.Content = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["From"] = Required("Twilio:FromNumber"),
            ["To"] = order.CustomerPhone!,
            ["Body"] = config.GetValue("Twilio:TrialMode", true)
                ? "sms_order_confirmation"
                : $"ShopFlow: {message.Body} Order {message.OrderId}"
        });
        using var response = await clients.CreateClient().SendAsync(request, cancellationToken);
        await EnsureAcceptedAsync(response, "Twilio SMS", cancellationToken);
    }

    private static string BuildText(NotificationMessage message, OrderCreated order)
    {
        var address = order.ShippingAddress!;
        var items = string.Join("\n", order.Items.Select(item =>
            $"{item.Name} × {item.Quantity} — {item.UnitPrice * item.Quantity:0.00} {order.Currency}"));
        return $"{message.Body}\nOrder: {order.OrderId}\n\n{items}\nTotal: {order.Total:0.00} {order.Currency}\n\n" +
            $"Ship to: {address.Name}\n{address.AddressLine1} {address.AddressLine2}\n{address.City}, {address.Region} {address.PostalCode}\n{address.Country}";
    }

    private static string BuildEmail(NotificationMessage message, OrderCreated order)
    {
        static string E(string? value) => HtmlEncoder.Default.Encode(value ?? string.Empty);
        var address = order.ShippingAddress!;
        var rows = string.Join("", order.Items.Select(item =>
            $"<tr><td>{E(item.Name)}</td><td>{item.Quantity}</td><td>{item.UnitPrice * item.Quantity:0.00} {E(order.Currency)}</td></tr>"));
        return $"""
            <div style="font-family:Arial,sans-serif;max-width:600px;color:#24382e">
              <h1 style="color:#35684f">ShopFlow</h1>
              <h2>{E(message.Subject)}</h2>
              <p>Hello {E(address.Name)},</p>
              <p>{E(message.Body)}</p>
              <p><strong>Order ID</strong> {order.OrderId}</p>
              <table style="width:100%;border-collapse:collapse" cellpadding="8" border="1">
                <tr><th>Item</th><th>Quantity</th><th>Amount</th></tr>{rows}
              </table>
              <p><strong>Total</strong> {order.Total:0.00} {E(order.Currency)}</p>
              <h3>Shipping address</h3>
              <p>{E(address.Name)}<br>{E(address.AddressLine1)}<br>{E(address.AddressLine2)}<br>
              {E(address.City)}, {E(address.Region)} {E(address.PostalCode)}<br>{E(address.Country)}</p>
            </div>
            """;
    }

    private string Required(string key) => !string.IsNullOrWhiteSpace(config[key])
        ? config[key]!
        : throw new InvalidOperationException($"Missing configuration: {key}");

    private static async Task EnsureAcceptedAsync(HttpResponseMessage response, string channel,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;
        var detail = await response.Content.ReadAsStringAsync(cancellationToken);
        throw new HttpRequestException($"{channel} rejected ({(int)response.StatusCode}): {detail}",
            null, response.StatusCode);
    }
}
