using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Notification.Application.Abstractions;
using Notification.Domain;

namespace Notification.Infrastructure.Senders;

public sealed class ExternalNotificationSender(
    IHttpClientFactory clients,
    IConfiguration config) : INotificationSender
{
    public async Task SendAsync(
        NotificationMessage message,
        CancellationToken cancellationToken)
    {
        var client = clients.CreateClient();

        var payload = new
        {
            sender = new
            {
                email = config["Brevo:SenderEmail"],
                name = "ShopFlow"
            },
            to = new[]
            {
                new { email = config["Brevo:TestRecipient"] }
            },
            subject = message.Subject,
            textContent = message.Body
        };

        using var emailRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "https://api.brevo.com/v3/smtp/email");

        emailRequest.Headers.Add("api-key", config["Brevo:ApiKey"]);
        emailRequest.Content = JsonContent.Create(payload);

        using var emailResponse = await client.SendAsync(
            emailRequest, cancellationToken);

        emailResponse.EnsureSuccessStatusCode();

        var sid = config["Twilio:AccountSid"];
        var token = config["Twilio:AuthToken"];

        using var smsRequest = new HttpRequestMessage(
            HttpMethod.Post,
            $"https://api.twilio.com/2010-04-01/Accounts/{sid}/Messages.json");

        var credentials = Convert.ToBase64String(
            System.Text.Encoding.UTF8.GetBytes($"{sid}:{token}"));

        smsRequest.Headers.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue(
                "Basic", credentials);

        smsRequest.Content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["From"] = config["Twilio:FromNumber"]!,
                ["To"] = config["Twilio:TestRecipient"]!,
                ["Body"] = message.Body
            });

        using var smsResponse = await client.SendAsync(
            smsRequest, cancellationToken);

        smsResponse.EnsureSuccessStatusCode();
    }
}
