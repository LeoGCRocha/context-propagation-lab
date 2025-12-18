using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Shared.Observability;

public static class ObservabilityExtensions
{
    public static IServiceCollection ConfigureOpenTelemetry(
        this IServiceCollection services,
        ActivitySource sourceName)
    {
        services.AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddProcessInstrumentation()
                    .AddAspNetCoreInstrumentation()
                    .AddOtlpExporter()
                    .AddRuntimeInstrumentation();
            })
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .SetErrorStatusOnException()
                    .AddAspNetCoreInstrumentation()
                    .AddOtlpExporter()
                    .AddSource(sourceName.Name);
            });

        return services;
    }
}