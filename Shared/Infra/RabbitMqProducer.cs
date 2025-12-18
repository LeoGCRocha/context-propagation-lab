using System.Text;
using RabbitMQ.Client;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Shared.Infra;

public sealed class RabbitMqProducer<T> : IRabbitMqProducer<T> where T : class
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly string _queueName;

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

    public Task PublishAsync(T message, CancellationToken cancellationToken = default)
    {
        var body = Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(message)
        );

        var properties = _channel.CreateBasicProperties();
        properties.Persistent = true;

        _channel.BasicPublish(
            exchange: "",
            routingKey: _queueName,
            basicProperties: properties,
            body: body);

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