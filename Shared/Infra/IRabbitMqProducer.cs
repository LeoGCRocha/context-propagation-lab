namespace Shared.Infra;

public interface IRabbitMqProducer<in T> where T : class
{
    public Task PublishAsync(T message, CancellationToken cancellationToken = default);
}