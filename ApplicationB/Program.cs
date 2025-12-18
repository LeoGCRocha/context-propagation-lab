using ApplicationB.Infra;
using ApplicationB.Observability;
using Shared.Infra;
using Shared.Infra.Interfaces;
using Shared.Observability;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRabbitMq(builder.Configuration);
builder.Services.AddSingleton<IConsumerBase, RabbitMqConsumer>();
builder.Services.AddHostedService<RabbitMqConsumerWorker>();
builder.Services.ConfigureOpenTelemetry(Source.ApplicationBSource);

var app = builder.Build();

app.Run();