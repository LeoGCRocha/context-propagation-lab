using Shared.Dtos;
using Shared.Infra;
using Shared.Observability;
using Shared.Infra.Interfaces;
using Microsoft.AspNetCore.Mvc;
using ApplicationA.Observability;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRabbitMq(builder.Configuration);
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