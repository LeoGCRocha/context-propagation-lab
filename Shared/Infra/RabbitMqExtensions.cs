using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using Shared.Infra.Interfaces;

namespace Shared.Infra;

public static class RabbitMqExtensions
{
    public static IServiceCollection AddRabbitMq(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<RabbitMqOptions>(
            configuration.GetSection("RabbitMq")
        );
        
        services.AddSingleton<ConnectionFactory>(sp =>
            {
                var connectionString = configuration.GetConnectionString("rmq");

                if (connectionString is null)
                    throw new ArgumentNullException($"Was expected a RMQ connection string");

                return new ConnectionFactory()
                {
                    Uri = new Uri(connectionString),
                    DispatchConsumersAsync = true
                };
            }
        );
        
        services.AddSingleton(typeof(IRabbitMqProducer<>), typeof(RabbitMqProducer<>));
        
        return services;
    }
}