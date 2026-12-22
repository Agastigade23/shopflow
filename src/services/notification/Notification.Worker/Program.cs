using Notification.Application.Abstractions;
using Notification.Application.Services;
using Notification.Infrastructure;

// Worker only: no public HTTP API. It consumes integration events and "sends" notifications.
var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddNotificationInfrastructure(builder.Configuration);

await builder.Build().RunAsync();
