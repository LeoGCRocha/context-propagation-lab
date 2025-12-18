namespace Shared.Infra;

public class RabbitMqOptions
{
    public string? QueueProducer { get; set; } = null;
    public string? QueueConsumption { get; set; } = null;
}