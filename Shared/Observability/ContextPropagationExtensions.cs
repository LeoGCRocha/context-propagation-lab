using System.Diagnostics;
using System.Text;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;
using RabbitMQ.Client;

namespace Shared.Observability;

public static class ContextPropagationExtensions
{
    public static void InjectTraceContext(this IBasicProperties properties, TextMapPropagator propagator)
    {
        var activity = Activity.Current;
        
        if (activity is null)
            return;

        properties.Headers ??= new Dictionary<string, object>();
        
        // Baggage is used to pass key-value pairs from one trace to another.
        // In some cases, you shouldn't use it.
        propagator.Inject(
            new PropagationContext(activity.Context, Baggage.Current),
            properties.Headers ??= new Dictionary<string, object>(), 
            (carrier, key, value) =>
            {
                carrier[key] = value;
            });
    }

    public static PropagationContext ExtractTraceContext(this IBasicProperties properties, TextMapPropagator propagator)
    {
        var headers = properties.Headers ?? new Dictionary<string, object>();

        return propagator.Extract(default, headers, ExtractFromHeaders);
    }

    private static IEnumerable<string> ExtractFromHeaders(IDictionary<string, object> carrier, string key)
    {
        if (carrier.TryGetValue(key, out object value))
        {
            if (value is byte[] bytes)
            {
                return new[] { Encoding.UTF8.GetString(bytes) };
            }
            
            return new[] { value?.ToString() };
        }

        return Enumerable.Empty<string>();
    }
}