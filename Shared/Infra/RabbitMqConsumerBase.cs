using System.Diagnostics;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;
using OpenTelemetry.Trace;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Infra.Interfaces;
using Shared.Observability;

namespace Shared.Infra;

public abstract class RabbitMqConsumerBase<T> : IConsumerBase, IAsyncDisposable
    where T : MessageBase
{
    private readonly IModel _channel;
    private readonly string _queueName;
    private readonly IConnection _connection;
    protected readonly ActivitySource ActivitySource;

    private static readonly TextMapPropagator Propagator =
        Propagators.DefaultTextMapPropagator;

    public RabbitMqConsumerBase(
        ConnectionFactory factory,
        IOptions<RabbitMqOptions> options,
        ActivitySource activitySource)
    {
        _queueName = options.Value.QueueConsumption
            ?? throw new ArgumentNullException("Was expected a queue name.");

        ActivitySource = activitySource;

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.QueueDeclare(
            queue: _queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var consumer = new AsyncEventingBasicConsumer(_channel);

        consumer.Received += async (_, args) =>
        {
            using var activity = StartActivityFromMessage(args.BasicProperties);

            try
            {
                var json = Encoding.UTF8.GetString(args.Body.ToArray());
                var message = JsonSerializer.Deserialize<T>(json)
                    ?? throw new InvalidOperationException("Failed to deserialize message");

                await HandleAsync(message, cancellationToken);

                _channel.BasicAck(args.DeliveryTag, multiple: false);
                activity?.SetStatus(ActivityStatusCode.Ok);
            }
            catch (Exception ex)
            {
                activity?.RecordException(ex);
                activity?.SetStatus(ActivityStatusCode.Error, ex.Message);

                _channel.BasicNack(
                    args.DeliveryTag,
                    multiple: false,
                    requeue: false);
            }
        };

        _channel.BasicConsume(
            queue: _queueName,
            autoAck: false,
            consumer: consumer);

        return Task.CompletedTask;
    }

    private Activity? StartActivityFromMessage(IBasicProperties properties)
    {
        var parentContext = properties.ExtractTraceContext(Propagator);

        Baggage.Current = parentContext.Baggage;

        var activity = ActivitySource.StartActivity(
            $"Consume message from {_queueName}",
            ActivityKind.Consumer,
            parentContext.ActivityContext);

        activity?.SetTag("message.system", "rabbitmq");
        activity?.SetTag("rabbitmq.queueName.source", _queueName);

        return activity;
    }

    public abstract Task HandleAsync(T message, CancellationToken ct);

    public ValueTask DisposeAsync()
    {
        _channel.Close();
        _connection.Close();
        _channel.Dispose();
        _connection.Dispose();

        return ValueTask.CompletedTask;
    }
}
