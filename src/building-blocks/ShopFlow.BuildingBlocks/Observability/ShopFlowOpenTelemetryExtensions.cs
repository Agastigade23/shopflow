using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace ShopFlow.BuildingBlocks.Observability;

public static class ShopFlowOpenTelemetryExtensions
{
    public static IServiceCollection AddShopFlowOpenTelemetry(
        this IServiceCollection services,
        IConfiguration configuration,
        string serviceName)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceName);

        var endpointValue = configuration["OpenTelemetry:Otlp:Endpoint"];
        Uri? endpoint = null;
        if (!string.IsNullOrWhiteSpace(endpointValue) &&
            !Uri.TryCreate(endpointValue, UriKind.Absolute, out endpoint))
        {
            throw new InvalidOperationException(
                "OpenTelemetry:Otlp:Endpoint must be an absolute URI.");
        }

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService(serviceName))
            .WithTracing(tracing =>
            {
                tracing.AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();

                if (endpoint is not null)
                {
                    tracing.AddOtlpExporter(options => options.Endpoint = endpoint);
                }
            })
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation();

                if (endpoint is not null)
                {
                    metrics.AddOtlpExporter(options => options.Endpoint = endpoint);
                }
            });

        return services;
    }
}
