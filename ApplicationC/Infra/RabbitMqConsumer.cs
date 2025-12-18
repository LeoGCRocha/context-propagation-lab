using ApplicationC.Observability;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Shared.Dtos;
using Shared.Infra;

namespace ApplicationC.Infra;

public class RabbitMqConsumer : RabbitMqConsumerBase<MessageDto>
{
    private readonly ILogger<RabbitMqConsumer> _logger;

    public RabbitMqConsumer(ConnectionFactory factory, IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqConsumer> logger)
        : base(factory, options, Source.ApplicationCSource)
    {
        _logger = logger;
    }

    public override async Task HandleAsync(MessageDto message, CancellationToken ct)
    {
        using var source = ActivitySource.StartActivity("Simulating message consumption at application C");

        _logger.LogInformation("{MessageId} / {MessageMessage} / {MessageOrigin}"
            , message.Id, message.Message, message.Origin);

        await Task.Delay(3500, ct);
    }
}