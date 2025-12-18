# Context Propagation Lab

A hands-on .NET 8 laboratory demonstrating **distributed tracing context propagation** across microservices using RabbitMQ as the message broker. This project showcases how to maintain trace continuity in event-driven architectures using OpenTelemetry.

## 🎯 Overview

This lab implements a distributed system with three applications communicating asynchronously via RabbitMQ, where trace context is propagated through message headers to maintain observability across service boundaries.

```mermaid
sequenceDiagram
    autonumber
    participant User
    participant A as Application A<br/>(Producer)
    participant QueueA as RabbitMQ<br/>Queue A
    participant B as Application B<br/>(Consumer/Producer)
    participant QueueB as RabbitMQ<br/>Queue B
    participant C as Application C<br/>(Consumer)

    User->>A: POST /message
    activate A
    Note over A: Start Activity<br/>(trace-id generated)
    A->>A: Inject trace context<br/>into message headers
    A->>QueueA: Publish message<br/>(with traceparent header)
    deactivate A
    A-->>User: 201 Created

    QueueA->>B: Consume message
    activate B
    Note over B: Extract trace context<br/>from headers
    Note over B: Create child Activity<br/>(same trace-id)
    B->>B: Process message<br/>(5s delay)
    B->>B: Inject trace context<br/>into new message
    B->>QueueB: Publish message<br/>(with traceparent header)
    deactivate B

    QueueB->>C: Consume message
    activate C
    Note over C: Extract trace context<br/>from headers
    Note over C: Create child Activity<br/>(same trace-id)
    C->>C: Process message<br/>(3.5s delay)
    Note over C: Trace complete ✓
    deactivate C
```

## 📁 Project Structure

| Project | Description |
|---------|-------------|
| **AppHost** | .NET Aspire orchestrator for local development |
| **ApplicationA** | HTTP API that receives requests and publishes messages to RabbitMQ |
| **ApplicationB** | Consumer that processes messages and forwards them to another queue |
| **ApplicationC** | Final consumer in the chain |
| **Shared** | Common infrastructure: RabbitMQ producer/consumer, observability extensions, DTOs |

## 🔄 Evolution - Commit by Commit

### Commit 1: `application a producer`

**Foundation Setup** - Established the basic infrastructure:

- Created the .NET Aspire AppHost for orchestrating services
- Set up **ApplicationA** with an HTTP endpoint (`POST /message`) that publishes messages to RabbitMQ
- Implemented the `RabbitMqProducer<T>` for generic message publishing
- Created `MessageBase` as the base class for all messages with auto-generated IDs
- Defined `MessageDto` as the concrete message type with `Message` and `Origin` properties
- Set up basic `RabbitMqExtensions` for DI registration and configuration

**Key files:**
- [Shared/Infra/RabbitMqProducer.cs](Shared/Infra/RabbitMqProducer.cs) - Initial producer implementation
- [ApplicationA/Program.cs](ApplicationA/Program.cs) - HTTP API with message publishing endpoint
- [Shared/Dtos/MessageDto.cs](Shared/Dtos/MessageDto.cs) - Message data transfer object

---

### Commit 2: `inject trace context`

**Context Propagation Implementation** - The core of distributed tracing:

#### Key Implementation: `ContextPropagationExtensions`

```csharp
public static class ContextPropagationExtensions
{
    public static void InjectTraceContext(this IBasicProperties properties, TextMapPropagator propagator)
    {
        var activity = Activity.Current;
        
        if (activity is null)
            return;

        properties.Headers ??= new Dictionary<string, object>();
        
        propagator.Inject(
            new PropagationContext(activity.Context, Baggage.Current),
            properties.Headers, 
            (carrier, key, value) => carrier[key] = value);
    }

    public static PropagationContext ExtractTraceContext(this IBasicProperties properties, TextMapPropagator propagator)
    {
        var headers = properties.Headers ?? new Dictionary<string, object>();
        return propagator.Extract(default, headers, ExtractFromHeaders);
    }
}
```

#### What was added:

1. **`InjectTraceContext`** - Extension method on `IBasicProperties` that:
   - Gets the current `Activity` (span)
   - Uses OpenTelemetry's `TextMapPropagator` to inject `traceparent` and `tracestate` headers
   - Supports baggage propagation for cross-service key-value pairs

2. **`ExtractTraceContext`** - Extracts the propagation context from message headers:
   - Handles byte array to string conversion (RabbitMQ stores headers as byte[])
   - Returns a `PropagationContext` with the parent's trace information

3. **`ObservabilityExtensions`** - Configures OpenTelemetry with:
   - Metrics: ASP.NET Core, HTTP client, process, and runtime instrumentation
   - Tracing: ASP.NET Core, HTTP client instrumentation with OTLP exporter
   - Custom `ActivitySource` registration for application-specific traces

4. **Activity Sources** - Each application defines its own `ActivitySource`:
   ```csharp
   internal static ActivitySource ApplicationASource = new ActivitySource("ApplicationASource");
   ```

5. **Producer Enhancement** - Updated `RabbitMqProducer` to:
   - Start a producer activity with `ActivityKind.Producer`
   - Inject trace context into message properties before publishing
   - Add semantic tags: `rabbitmq.queueName.destination`, `rabbitmq.message.id`

---

### Commit 3: `consumers implementation`

**Consumer Chain with Context Restoration** - Completing the trace flow:

#### Key Implementation: `RabbitMqConsumerBase<T>`

```csharp
private Activity? StartActivityFromMessage(IBasicProperties properties)
{
    var parentContext = properties.ExtractTraceContext(Propagator);

    Baggage.Current = parentContext.Baggage;

    var activity = ActivitySource.StartActivity(
        $"Consume message from {_queueName}",
        ActivityKind.Consumer,
        parentContext.ActivityContext);  // Links to parent trace!

    activity?.SetTag("message.system", "rabbitmq");
    activity?.SetTag("rabbitmq.queueName.source", _queueName);

    return activity;
}
```

#### What was added:

1. **`RabbitMqConsumerBase<T>`** - Abstract base class that:
   - Extracts trace context from incoming message headers
   - Restores the `Baggage.Current` for cross-service context
   - Creates a new activity as a **child of the original trace**
   - Provides abstract `HandleAsync` method for concrete implementations

2. **`RabbitMqConsumerWorker`** - Background service that starts consumers as hosted services

3. **ApplicationB Consumer** - Implements the consumer that:
   - Receives messages from ApplicationA's queue
   - Processes the message (simulated with 5-second delay)
   - **Forwards to ApplicationC** - maintaining the same trace context!

4. **ApplicationC Consumer** - Final consumer that:
   - Receives messages from ApplicationB's queue
   - Completes the processing chain

## 🔑 Key Concepts

### W3C Trace Context

The implementation uses the W3C Trace Context standard headers:
- **`traceparent`**: Contains trace-id, parent-id, and trace-flags
- **`tracestate`**: Vendor-specific trace information

### The Propagation Flow

```
1. HTTP Request arrives at ApplicationA
   └── Activity starts (new trace-id generated)
   
2. ApplicationA publishes to RabbitMQ
   └── InjectTraceContext() writes traceparent to message headers
   
3. ApplicationB consumes the message
   └── ExtractTraceContext() reads traceparent from headers
   └── New Activity created with parent = extracted context
   
4. ApplicationB publishes to next queue
   └── Same pattern: inject current activity context
   
5. ApplicationC consumes
   └── Extract, create child activity, process
   
Result: Single trace-id spans all three services!
```

### Semantic Conventions

The implementation follows OpenTelemetry semantic conventions for messaging:
- `message.system`: `rabbitmq`
- `rabbitmq.queueName.destination`: Target queue name (producer)
- `rabbitmq.queueName.source`: Source queue name (consumer)
- `rabbitmq.message.id`: Unique message identifier

## 🛠️ Technology Stack

- **.NET 8** - Runtime
- **.NET Aspire** - Orchestration and local development
- **RabbitMQ** - Message broker
- **OpenTelemetry** - Observability framework
  - `OpenTelemetry.Exporter.OpenTelemetryProtocol`
  - `OpenTelemetry.Extensions.Hosting`
  - `OpenTelemetry.Instrumentation.AspNetCore`
  - `OpenTelemetry.Instrumentation.Http`
  - `OpenTelemetry.Instrumentation.Runtime`
  - `OpenTelemetry.Instrumentation.Process`

## 🚀 Running the Lab

1. **Prerequisites**
   - .NET 8 SDK
   - Docker (for RabbitMQ via Aspire)

2. **Start the Aspire Host**
   ```bash
   cd AppHost
   dotnet run
   ```

3. **Send a test message**
   ```bash
   curl -X POST http://localhost:<port>/message \
     -H "Content-Type: application/json" \
     -d '{"message": "Hello distributed world!", "origin": "test"}'
   ```

4. **Observe the traces**
   - Connect your OTLP-compatible backend (Jaeger, Zipkin, etc.)
   - View the complete trace spanning all three applications

## 📊 Expected Trace Structure

```
Trace: abc123...
│
├── [ApplicationA] Starting the request
│   └── [ApplicationA] Starting message publishing to queue-a
│
├── [ApplicationB] Consume message from queue-a
│   ├── [ApplicationB] Simulating message consumption at application B
│   └── [ApplicationB] Starting message publishing to queue-b
│
└── [ApplicationC] Consume message from queue-b
    └── [ApplicationC] Simulating message consumption at application C
```

## 📚 Key Takeaways

1. **Context propagation requires explicit implementation** - Unlike HTTP (where headers flow naturally), messaging systems need manual injection/extraction

2. **Use the W3C standard** - OpenTelemetry's `Propagators.DefaultTextMapPropagator` handles W3C Trace Context automatically

3. **Baggage flows with context** - Cross-service key-value pairs can be propagated alongside trace context

4. **Parent context links traces** - When creating consumer activities, pass `parentContext.ActivityContext` to maintain the trace hierarchy

5. **Semantic conventions matter** - Consistent tagging enables better trace analysis and correlation

## 📖 References

- [W3C Trace Context Specification](https://www.w3.org/TR/trace-context/)
- [OpenTelemetry .NET Documentation](https://opentelemetry.io/docs/instrumentation/net/)
- [OpenTelemetry Messaging Semantic Conventions](https://opentelemetry.io/docs/specs/semconv/messaging/)
