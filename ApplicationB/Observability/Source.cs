using System.Diagnostics;

namespace ApplicationB.Observability;

internal static class Source
{
    internal static ActivitySource ApplicationBSource = new ActivitySource("ApplicationBSource");
}