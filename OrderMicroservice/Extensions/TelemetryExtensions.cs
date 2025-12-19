using System.Diagnostics.Metrics;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

namespace OrderMicroservice.Extensions;

public static class TelemetryExtensions
{
    public static IServiceCollection AddBasicTelemetry(this IServiceCollection services)
    {
        var serviceName = "OrderService";

        services.AddSingleton(new Meter(serviceName));

        services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(serviceName))
            .WithMetrics(metrics =>
            {
                metrics
                    .AddMeter(serviceName)
                    .AddPrometheusExporter();
            });

        return services;
    }
}