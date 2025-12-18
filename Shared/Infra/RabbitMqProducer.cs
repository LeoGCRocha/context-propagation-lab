using System.Diagnostics;
using System.Text;
using RabbitMQ.Client;
using System.Text.Json;
using Microsoft.Extensions.Options;
using OpenTelemetry.Context.Propagation;
using Shared.Infra.Interfaces;
using Shared.Observability;

namespace Shared.Infra;

public sealed class RabbitMqProducer<T> : IRabbitMqProducer<T> where T : MessageBase
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly string _queueName;
    private static readonly TextMapPropagator Propagator = Propagators.DefaultTextMapPropagator;

    public RabbitMqProducer(ConnectionFactory factory, IOptions<RabbitMqOptions> options)
    {
        var queueNameRef = options.Value.QueueProducer;

        _queueName = queueNameRef ?? throw new ArgumentNullException($"Was expected a queueName.");

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();

        _channel.QueueDeclare(
            queue: _queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null);
    }

    public Task PublishAsync(T message, ActivitySource source, CancellationToken cancellationToken = default)
    {
        using var activity = source.StartActivity($"Starting message publishing to {_queueName}", ActivityKind.Producer);

        activity?.SetTag("rabbitmq.queueName.destination", _queueName);
        activity?.SetTag("rabbitmq.message.id", message.Id);
        activity?.SetTag("message.system", "rabbbitmq");

        try
        {
            var body = Encoding.UTF8.GetBytes(
                JsonSerializer.Serialize(message)
            );

            var properties = _channel.CreateBasicProperties();
            properties.Persistent = true;
            properties.InjectTraceContext(Propagator);
            
            _channel.BasicPublish(
                exchange: "",
                routingKey: _queueName,
                basicProperties: properties,
                body: body);

            activity?.SetStatus(ActivityStatusCode.Ok);
        }
        catch (Exception ex)
        {
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
        }

        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _channel.Close();
        _connection.Close();
        _channel.Dispose();
        _connection.Dispose();
        
        return ValueTask.CompletedTask;
    }
}