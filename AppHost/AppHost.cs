using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;

var builder = DistributedApplication.CreateBuilder(args);

var rmq = builder.AddRabbitMQ("rmq")
    .WithLifetime(ContainerLifetime.Persistent)
    .WithManagementPlugin();

builder.AddProject<Projects.ApplicationA>("application-a-api")
    .WithReference(rmq)
    .WaitFor(rmq);

builder.AddProject<Projects.ApplicationB>("application-b-api")
    .WithReference(rmq)
    .WaitFor(rmq);

builder.AddProject<Projects.ApplicationC>("application-c-api")
    .WithReference(rmq)
    .WaitFor(rmq);

builder.Build().Run();

