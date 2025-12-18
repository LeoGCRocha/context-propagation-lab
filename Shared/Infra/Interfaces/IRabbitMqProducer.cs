using System.Diagnostics;

namespace Shared.Infra.Interfaces;

public interface IRabbitMqProducer<in T> where T : class
{
    public Task PublishAsync(T message, ActivitySource source, CancellationToken cancellationToken = default);
}