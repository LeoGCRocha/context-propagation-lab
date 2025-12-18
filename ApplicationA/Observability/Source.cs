using System.Diagnostics;

namespace ApplicationA.Observability;

internal static class Source
{
    internal static ActivitySource ApplicationASource = new ActivitySource("ApplicationASource");
}