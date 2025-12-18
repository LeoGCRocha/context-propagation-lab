using Shared.Dtos;
using Shared.Infra;
using RabbitMQ.Client;
using Shared.Infra.Interfaces;
using ApplicationB.Observability;
using Microsoft.Extensions.Options;

namespace ApplicationB.Infra;

public class RabbitMqConsumer : RabbitMqConsumerBase<MessageDto>
{
    private readonly ILogger<RabbitMqConsumer> _logger;
    private readonly IRabbitMqProducer<MessageDto> _producer;

    public RabbitMqConsumer(ConnectionFactory factory, IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqConsumer> logger, IRabbitMqProducer<MessageDto> producer)
        : base(factory, options, Source.ApplicationBSource)
    {
        _logger = logger;
        _producer = producer;
    }

    public override async Task HandleAsync(MessageDto message, CancellationToken ct)
    {
        using var source = ActivitySource.StartActivity("Simulating message consumption at application B");

        _logger.LogInformation("{MessageId} / {MessageMessage} / {MessageOrigin}"
            , message.Id, message.Message, message.Origin);

        await Task.Delay(5000, ct);
        
        _logger.LogInformation("Fake processing just finished. Sending message to next queue.");

        await _producer.PublishAsync(message, Source.ApplicationBSource, ct);
    }
}