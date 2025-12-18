using System.Diagnostics;

namespace ApplicationC.Observability;

internal static class Source
{
    internal static ActivitySource ApplicationCSource = new ActivitySource("ApplicationCSource");
}