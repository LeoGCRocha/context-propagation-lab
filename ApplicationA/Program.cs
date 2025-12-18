using ApplicationA.Observability;
using Shared.Dtos;
using Shared.Infra;
using RabbitMQ.Client;
using Microsoft.AspNetCore.Mvc;
using Shared.Observability;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection("RabbitMq")
);

builder.Services.AddSingleton<ConnectionFactory>(sp =>
    {
        var configuration = sp.GetRequiredService<IConfiguration>();
        var connectionString = configuration.GetConnectionString("rmq");

        if (connectionString is null)
            throw new ArgumentNullException($"Was expected a RMQ connection string");

        return new ConnectionFactory()
        {
            Uri = new Uri(connectionString)
        };
    }
);

builder.Services.AddScoped(typeof(IRabbitMqProducer<>), typeof(RabbitMqProducer<>));
builder.Services.ConfigureOpenTelemetry(Source.ApplicationASource);

var app = builder.Build();

app.MapPost("/message",
    async ([FromServices] IRabbitMqProducer<MessageDto> producer, [FromBody] MessageDto messageInput) =>
    {
        using var activity = Source.ApplicationASource.StartActivity("Starting the request");
        
        await producer.PublishAsync(messageInput, Source.ApplicationASource);
        
        return Results.Created();
    });

app.Run();