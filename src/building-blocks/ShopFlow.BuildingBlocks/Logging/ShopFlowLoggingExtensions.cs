using Microsoft.Extensions.Hosting;
using Serilog;

namespace ShopFlow.BuildingBlocks.Logging;

public static class ShopFlowLoggingExtensions
{
    public static IHostBuilder UseShopFlowSerilog(this IHostBuilder hostBuilder)
    {
        ArgumentNullException.ThrowIfNull(hostBuilder);

        return hostBuilder.UseSerilog((context, services, logger) =>
        {
            logger.ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Service", context.HostingEnvironment.ApplicationName)
                .WriteTo.Console();
        });
    }
}
