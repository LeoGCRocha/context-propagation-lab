using Shared.Infra.Interfaces;
using Microsoft.Extensions.Hosting;

namespace Shared.Infra;

public class RabbitMqConsumerWorker : BackgroundService
{
    private readonly IConsumerBase _consumer;

    public RabbitMqConsumerWorker(IConsumerBase consumer)
    {
        _consumer = consumer;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _consumer.StartAsync(stoppingToken);
    }
}