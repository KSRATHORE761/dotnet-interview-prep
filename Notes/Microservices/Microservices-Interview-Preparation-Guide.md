# Microservices (C# / .NET): Complete Interview Notes

**Format per topic:** Interview Definition → Remember This (analogy + one-liner) → Bad code / bad design → Good code / good design → Where you've seen it in .NET → Common mistakes → Interview Q&A.

**Plan:** about 20 hours of reading and practice + 3-4 hour project (see the end).

| # | Topic | Hours |
|---|-------|-------|
| 1 | Monolith vs Microservices, service boundaries, DDD | 1.5 |
| 2 | Communication: REST, gRPC, messaging, RabbitMQ, Kafka | 3 |
| 3 | API Gateway, BFF, service discovery, config | 1.5 |
| 4 | Data: DB per service, eventual consistency, Saga, Outbox, CQRS, Event Sourcing | 4 |
| 5 | Resilience: Polly, circuit breaker, retry, idempotency | 2 |
| 6 | Auth: JWT, OAuth2/OIDC, token propagation | 1.5 |
| 7 | Observability: logs, correlation ID, tracing, health checks | 2 |
| 8 | Docker, Compose, Kubernetes basics | 3 |
| 9 | Testing and deployment | 1 |
| 10 | Scenario questions and design practice | 1.5 |

---

# 1. Monolith vs Microservices, Service Boundaries, DDD

## Interview definitions
- **Monolith:** one application, built and deployed as a single unit, usually with one database.
- **Microservices architecture:** an application built as a set of small, independent services. Each service owns one business capability, has its own database, is deployed on its own, and talks to others over the network (HTTP, gRPC or messages).
- **Bounded Context (DDD):** a boundary inside which a word (like "Customer" or "Order") has one clear meaning. Each microservice usually maps to one bounded context.
- **Domain-Driven Design (DDD):** a way of designing software around the business domain, using the business's own language (the "ubiquitous language").
- **Loose coupling:** services know as little as possible about each other.
- **High cohesion:** things that change together live together.

## Remember This
**Analogy:** A monolith is one big shop where one team does everything. If the billing counter breaks, the whole shop closes. Microservices are a food court: each stall (pizza, coffee, sushi) runs on its own. One stall closing does not close the court, but now you need signs, a payment system and rules to keep stalls working together.

**One-line answer:** Microservices let teams build, deploy and scale parts of a system independently, at the cost of much higher complexity (network, data consistency, operations).

## Comparison

| | Monolith | Microservices |
|---|----------|---------------|
| Deployment | One unit | Each service separately |
| Scaling | Scale everything | Scale only the busy service |
| Tech stack | One | Can differ per service |
| Data | One shared DB | Database per service |
| Failures | One bug can bring everything down | Failures can be isolated (if designed well) |
| Complexity | Simple at start | Complex from day one |
| Team size fit | Small teams | Many teams |
| Testing | Easy end-to-end | Harder (many moving parts) |
| Performance | In-process calls (fast) | Network calls (slower, can fail) |

## How to find service boundaries
1. Talk to the business and find the **capabilities** (Ordering, Payments, Inventory, Shipping, Notifications).
2. Group things that **change together** and share the same language.
3. Each service owns its **own data**. If two services keep needing the same tables, the boundary is probably wrong.
4. Prefer **business-based** splits, not technical ones (not "DatabaseService" or "ValidationService").

## Bad design: split by technical layer
```
UiService  →  BusinessLogicService  →  DataAccessService  →  one shared DB
```
Every feature change touches all three services. They are deployed together, so you have the pain of microservices without the benefits (a "distributed monolith").

## Good design: split by business capability
```
OrderService (Orders DB)   PaymentService (Payments DB)   InventoryService (Inventory DB)
        \________________ communicate via events / APIs ________________/
```
Each service can change, deploy and scale on its own.

## Bad code vs good code (coupling)
```csharp
// BAD: Order service reaches into another service's database
var price = await _ordersDb.Database
    .SqlQueryRaw<decimal>("SELECT Price FROM InventoryDb.dbo.Products WHERE Id = {0}", productId)
    .FirstAsync();

// GOOD: ask the owner through its API (or use data it published via events)
var product = await _inventoryClient.GetProductAsync(productId);
var price = product.Price;
```

## Where you've seen it in .NET
- Separate ASP.NET Core Web API projects, each with its own `Program.cs`, `DbContext` and Dockerfile.
- .NET Aspire and `docker compose` to run many services together locally.
- Modular monolith: one deployable with strict module boundaries (a good first step before microservices).

## When NOT to use microservices
- Small team, new product, requirements still changing: start with a **modular monolith**.
- No DevOps maturity (CI/CD, monitoring, containers).
- Strong need for ACID transactions across everything.
- "Because it's trendy" is not a reason.

## Common mistakes
- **Distributed monolith:** services call each other in long chains and must be deployed together.
- Sharing one database between services.
- Splitting too small ("nano-services"): one table = one service.
- Starting with microservices before understanding the domain.

## Interview Q&A
**Q: What is a microservice?**
A: A small, independently deployable service that owns one business capability and its own data, and communicates over the network.

**Q: Advantages?**
A: Independent deployment and scaling, fault isolation, team autonomy, technology flexibility, smaller codebases.

**Q: Disadvantages?**
A: Network latency and failures, data consistency is harder, complex testing and debugging, higher operational cost (monitoring, CI/CD, containers).

**Q: How do you decide the size of a service?**
A: By business capability and team ownership, not lines of code. A good test: can one small team own it, and can it be deployed without coordinating with others?

**Q: What is a distributed monolith?**
A: Services that look separate but are tightly coupled (shared DB, chained calls, deployed together). It has all the costs of microservices and none of the benefits.

**Q: What is a modular monolith?**
A: One deployable application split into well-separated modules with clear boundaries. It is often the best starting point, and modules can later become services.

**Q: What is a bounded context?**
A: A boundary where terms have one clear meaning. "Customer" in Billing (payment details) differs from "Customer" in Support (tickets), so they are separate contexts and usually separate services.

---

# 2. Communication: REST, gRPC, Messaging, RabbitMQ, Kafka

## Interview definitions
- **Synchronous communication:** the caller sends a request and **waits** for the response (REST, gRPC). Both services must be up at the same time.
- **Asynchronous communication:** the caller sends a message and **does not wait**. A broker delivers it later (RabbitMQ, Kafka, Azure Service Bus).
- **REST:** HTTP-based style using JSON, resource URLs and verbs (GET, POST, PUT, DELETE). Easy, human readable, widely supported.
- **gRPC:** a high-performance RPC framework by Google using HTTP/2 and **Protocol Buffers** (binary). Strongly typed contracts, supports streaming.
- **Message broker:** middleware that receives messages from producers and delivers them to consumers (it holds them safely until consumers are ready).
- **Command vs Event:** a **command** tells someone to do something ("ChargeCustomer"), sent to one receiver. An **event** says something already happened ("OrderPlaced"), published to anyone interested.
- **Queue vs Topic:** a **queue** delivers each message to one consumer (work sharing). A **topic** (pub/sub) delivers a copy to every subscriber.
- **Kafka:** a distributed, append-only **event log**. Messages are kept for a retention time and consumers can replay them. Built for very high throughput.
- **RabbitMQ:** a traditional **message broker** with exchanges and queues. Messages are removed once acknowledged. Good for task queues and routing.

## Remember This
**Analogy:** Sync = a phone call (both must be there, you wait on the line). Async = a WhatsApp message (send it, carry on, they reply when ready).

**One-line answer:** Use sync (REST/gRPC) when you need an answer right now; use async messaging when you can work later and want services decoupled and resilient.

## Choosing

| Need | Use |
|------|-----|
| Public API, browsers, simple CRUD | REST |
| Internal service-to-service, fast, typed | gRPC |
| Notify others something happened, decouple services | Events via broker |
| Background jobs, work queues | RabbitMQ / Service Bus queue |
| Huge event streams, replay, analytics | Kafka |

## Bad design: long synchronous chain
```csharp
// OrderService calls everything in sequence and waits for each
public async Task PlaceOrder(Order o)
{
    using var http = new HttpClient();                    // new client each time (socket exhaustion)
    await http.PostAsJsonAsync("http://inventory/reserve", o);
    await http.PostAsJsonAsync("http://payment/charge", o);
    await http.PostAsJsonAsync("http://shipping/create", o);
    await http.PostAsJsonAsync("http://email/send", o);   // if email is down, order fails!
}
```
Problems: one slow or failed service breaks the whole request, high latency, tight coupling, and `new HttpClient()` per call can exhaust sockets.

## Good design 1: typed HttpClient for calls that must be synchronous
```csharp
public interface IInventoryClient { Task<bool> ReserveAsync(Guid productId, int qty, CancellationToken ct); }

public class InventoryClient : IInventoryClient
{
    private readonly HttpClient _http;
    public InventoryClient(HttpClient http) => _http = http;

    public async Task<bool> ReserveAsync(Guid productId, int qty, CancellationToken ct)
    {
        var res = await _http.PostAsJsonAsync("api/reservations", new { productId, qty }, ct);
        return res.IsSuccessStatusCode;
    }
}

// Program.cs
builder.Services.AddHttpClient<IInventoryClient, InventoryClient>(c =>
    c.BaseAddress = new Uri("http://inventory-api:8080/"));
```

## Good design 2: events for everything that doesn't need an immediate answer
```csharp
// Shared contract (in a small shared package/project)
public record OrderPlaced(Guid OrderId, decimal Total, string CustomerEmail);

// Publisher (OrderService), using MassTransit
public class OrderService
{
    private readonly IPublishEndpoint _publish;
    public OrderService(IPublishEndpoint publish) => _publish = publish;

    public async Task PlaceOrderAsync(Order order)
    {
        // ... save order ...
        await _publish.Publish(new OrderPlaced(order.Id, order.Total, order.CustomerEmail));
    }
}

// Consumer (NotificationService)
public class OrderPlacedConsumer : IConsumer<OrderPlaced>
{
    public async Task Consume(ConsumeContext<OrderPlaced> context)
    {
        var msg = context.Message;
        // send email to msg.CustomerEmail
        await Task.CompletedTask;
    }
}

// Program.cs (NotificationService)
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<OrderPlacedConsumer>();
    x.UsingRabbitMq((ctx, cfg) =>
    {
        cfg.Host("rabbitmq", "/", h => { h.Username("guest"); h.Password("guest"); });
        cfg.ConfigureEndpoints(ctx);
    });
});
```
If the notification service is down, the order workflow can still continue and the broker can retain the message for later processing, assuming the message was durably published and broker availability/persistence are configured appropriately. For reliable publication from the database, use an Outbox rather than a simple database-save-then-publish sequence.

## gRPC in 30 seconds
```proto
// inventory.proto
syntax = "proto3";
option csharp_namespace = "Inventory.Grpc";

service InventoryService {
  rpc Reserve (ReserveRequest) returns (ReserveReply);
}
message ReserveRequest { string product_id = 1; int32 quantity = 2; }
message ReserveReply   { bool success = 1; }
```
```csharp
// Server
public class InventoryGrpcService : InventoryService.InventoryServiceBase
{
    public override Task<ReserveReply> Reserve(ReserveRequest request, ServerCallContext context)
        => Task.FromResult(new ReserveReply { Success = true });
}
// Server Program.cs: builder.Services.AddGrpc(); app.MapGrpcService<InventoryGrpcService>();

// Client Program.cs
builder.Services.AddGrpcClient<InventoryService.InventoryServiceClient>(o =>
    o.Address = new Uri("http://inventory-api:8080"));
```

## RabbitMQ vs Kafka

| | RabbitMQ | Kafka |
|---|----------|-------|
| Model | Smart broker, routes messages to queues | Distributed commit log |
| After consume | Message removed (ack) | Message kept until retention ends |
| Replay | No (not by default) | Yes, consumers can re-read |
| Throughput | Moderate-high | Very high |
| Ordering | Per queue | Per partition |
| Best for | Task queues, routing, request workflows | Event streaming, analytics, event sourcing |

## Message delivery guarantees
- **At most once:** may lose messages, never duplicates.
- **At least once:** never loses, but **can duplicate** (the common default, so consumers must be **idempotent**, see topic 5).
- **Exactly once:** very hard end to end; usually achieved as "at least once + idempotent consumer".

## Where you've seen it in .NET
- `HttpClient` / `IHttpClientFactory`, Refit, Grpc.AspNetCore
- **MassTransit**, NServiceBus, Azure Service Bus SDK, `RabbitMQ.Client`, Confluent.Kafka
- `Channel<T>` for in-process queues

## Common mistakes
- `new HttpClient()` in every call (socket exhaustion). Use `IHttpClientFactory`.
- Long synchronous call chains (A → B → C → D).
- Treating messages as exactly-once and not handling duplicates.
- Putting huge payloads in messages (send an ID, fetch the data, or use a claim-check).
- No dead-letter queue handling for failing messages.
- Changing message contracts in a breaking way (version them, add fields instead of removing).

## Interview Q&A
**Q: REST vs gRPC?**
A: REST is text (JSON) over HTTP, simple and universal. gRPC is binary (Protobuf) over HTTP/2: faster, strongly typed, supports streaming, but browsers need gRPC-Web. Use REST for public APIs and gRPC for internal calls.

**Q: When use async messaging over sync calls?**
A: When the caller doesn't need an immediate result, when you want to decouple services, absorb traffic spikes, or keep working when the other service is down.

**Q: What is a dead-letter queue?**
A: A queue where messages go after repeated failures or expiry, so they don't block the main queue and can be inspected or retried later.

**Q: How do you handle duplicate messages?**
A: Make consumers idempotent: store processed message IDs or design operations so repeating them has no extra effect.

**Q: What is an exchange in RabbitMQ?**
A: The entry point that receives messages from producers and routes them to queues using bindings. Types: direct, fanout, topic, headers.

**Q: How does Kafka guarantee ordering?**
A: Only within a **partition**. Messages with the same key go to the same partition, so ordering per key is preserved.

**Q: What is a consumer group in Kafka?**
A: A set of consumers that share partitions of a topic so each message is processed by only one consumer in the group, which allows parallel scaling.

**Q: Why is event-driven communication better for loose coupling?**
A: The publisher doesn't know who consumes the event. New consumers can be added without changing the publisher.

---

# 3. API Gateway, BFF, Service Discovery, Configuration

## Interview definitions
- **API Gateway:** a single entry point for clients. It routes requests to the right service and handles cross-cutting concerns like authentication, rate limiting, SSL, logging and caching.
- **BFF (Backend for Frontend):** a gateway made specifically for one type of client (web, mobile), shaping data for that client's needs.
- **Service Discovery:** a way for services to find each other's addresses automatically, since instances start, stop and change IPs.
- **Load Balancing:** spreading requests across several instances of a service.
- **Centralized configuration:** keeping settings and secrets outside the code in one managed place (Azure App Configuration, Key Vault, Consul, Kubernetes ConfigMaps/Secrets).

## Remember This
**Analogy:** An API gateway is the reception desk of a big building. Visitors don't wander the floors; reception checks their ID and sends them to the right office. Service discovery is the building directory that updates itself when offices move.

**One-line answer:** The gateway gives clients one address and handles common concerns, while service discovery lets services find each other without hard-coded addresses.

## Bad design: client talks to every service
```
Mobile app → http://orders:5001
           → http://payments:5002
           → http://inventory:5003
```
The client knows all internal addresses, must handle auth for each, makes many calls, and any internal change breaks the client.

## Good design: single gateway with YARP
```
Client → API Gateway (YARP) → /orders/**   → orders-api
                            → /payments/** → payments-api
```
```csharp
// Gateway Program.cs
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
var app = builder.Build();
app.MapReverseProxy();
app.Run();
```
```json
// appsettings.json (gateway)
{
  "ReverseProxy": {
    "Routes": {
      "orders-route": {
        "ClusterId": "orders-cluster",
        "Match": { "Path": "/orders/{**catch-all}" },
        "Transforms": [ { "PathRemovePrefix": "/orders" } ]
      },
      "payments-route": {
        "ClusterId": "payments-cluster",
        "Match": { "Path": "/payments/{**catch-all}" },
        "Transforms": [ { "PathRemovePrefix": "/payments" } ]
      }
    },
    "Clusters": {
      "orders-cluster":   { "Destinations": { "d1": { "Address": "http://orders-api:8080/" } } },
      "payments-cluster": { "Destinations": { "d1": { "Address": "http://payments-api:8080/" } } }
    }
  }
}
```
Add authentication and rate limiting in the gateway pipeline:
```csharp
builder.Services.AddRateLimiter(o => o.AddFixedWindowLimiter("default", w =>
{
    w.PermitLimit = 100;
    w.Window = TimeSpan.FromMinutes(1);
}));
// ... app.UseRateLimiter(); and in routes: "RateLimiterPolicy": "default"
```

## BFF idea
Web BFF returns a rich page model; Mobile BFF returns a smaller payload. Each BFF aggregates calls to several services so the client makes one request.

## Service discovery
| Type | How | Examples |
|------|-----|----------|
| Client-side | Client asks a registry for addresses, picks one | Consul, Eureka |
| Server-side | Load balancer/platform resolves the name | Kubernetes Services, Docker Compose DNS |

In Docker Compose and Kubernetes, service DNS can resolve names such as `http://orders-api:8080`. DNS resolution does not guarantee that the target is healthy or ready; callers still need timeouts, retries where safe, and health-aware routing.

## Configuration
```csharp
// Order of precedence (later wins): appsettings.json → appsettings.{Env}.json → env variables → command line
builder.Configuration.AddEnvironmentVariables();

public class PaymentOptions { public string ApiUrl { get; set; } = ""; }
builder.Services.Configure<PaymentOptions>(builder.Configuration.GetSection("Payment"));
```
Rule: **no secrets in code or in the Git repo**. Use environment variables, Key Vault or Kubernetes Secrets.

## Where you've seen it in .NET
- **YARP** (Microsoft reverse proxy), **Ocelot**, Azure API Management
- `IOptions<T>`, `IConfiguration`, Azure Key Vault, Azure App Configuration
- .NET Aspire service discovery

## Common mistakes
- Putting business logic in the gateway (it becomes a bottleneck and a monolith).
- Single gateway as a single point of failure with no redundancy.
- Hard-coded service URLs in code.
- Secrets in `appsettings.json` committed to Git.

## Interview Q&A
**Q: Why use an API Gateway?**
A: One entry point, simpler clients, and central handling of auth, rate limiting, logging, SSL termination and routing.

**Q: Gateway vs Load Balancer?**
A: A load balancer spreads traffic over instances of *one* service (mostly Layer 4/7 routing). A gateway routes to *different* services and adds API-level features (auth, transformation, aggregation).

**Q: What is BFF and why?**
A: A gateway per client type so each client gets exactly the data shape it needs, avoiding one-size-fits-all APIs.

**Q: What is service discovery?**
A: A mechanism that lets services find each other's network locations dynamically instead of hard-coding them.

**Q: Client-side vs server-side discovery?**
A: Client-side: client queries a registry and chooses an instance. Server-side: a router/load balancer does it (Kubernetes).

**Q: Gateway vs Aggregator?**
A: A gateway routes; an aggregator calls several services and combines their responses into one reply (BFFs often do both).

---

# 4. Data Management: DB per Service, Eventual Consistency, Saga, Outbox, CQRS, Event Sourcing

This is the hardest and most-asked part. Take your time.

## Interview definitions
- **Database per service:** each service owns its database; no other service reads or writes it directly. Others must use the service's API or events.
- **ACID transaction:** all-or-nothing change inside one database (Atomicity, Consistency, Isolation, Durability).
- **Distributed transaction:** one transaction across many services/databases (e.g. 2PC, Two-Phase Commit). Slow, fragile and mostly avoided in microservices.
- **Eventual consistency:** data across services may be temporarily different but will become consistent after a short time.
- **CAP theorem:** during a network partition, a distributed system must trade off strong Consistency against Availability. Partition tolerance is assumed because networks can fail; the practical choice during a partition is whether to reject some operations to preserve consistency or continue responding with potentially stale data. Do not reduce this to a simplistic claim that every microservices system always chooses AP.
- **Saga:** a sequence of local transactions across services. If a step fails, **compensating transactions** undo earlier steps.
- **Compensating transaction:** an action that reverses the business effect of an earlier step (e.g. "RefundPayment" for "ChargePayment").
- **Choreography:** services react to each other's events, with no central controller.
- **Orchestration:** a central orchestrator tells each service what to do next.
- **Transactional Outbox:** save the business change and the message to send in the **same local transaction**; a background worker then publishes the message. Prevents lost or phantom messages.
- **Inbox / Idempotent consumer:** the receiver records processed message IDs to ignore duplicates.
- **CQRS (Command Query Responsibility Segregation):** separate models for writing data (commands) and reading data (queries).
- **Event Sourcing:** store every change as an immutable event instead of only the latest state; current state = replaying events.

## Remember This
**Analogy (Saga):** Booking a holiday: flight, hotel, car. If the car booking fails, you cancel the hotel and flight (compensation). There's no single "undo everything" button, so each step has its own undo.

**One-line answer:** In microservices each service owns its data, and multi-service business processes are handled with Sagas and events (eventual consistency) instead of distributed transactions.

## 4.1 Database per service

### Bad
```
OrderService ─┐
PaymentService├──► ONE shared database (any service can join any table)
InventoryService┘
```
Schema changes break other services; services can't deploy or scale independently.

### Good
```
OrderService → OrdersDb      PaymentService → PaymentsDb      InventoryService → InventoryDb
```
Need data from another service? Call its API, or **keep a local copy** updated from its events (a read model).

## 4.2 The dual-write problem and the Outbox pattern

### Bad code (dual write)
```csharp
public async Task PlaceOrderAsync(Order order)
{
    _db.Orders.Add(order);
    await _db.SaveChangesAsync();                      // 1. DB committed
    await _publish.Publish(new OrderPlaced(order.Id)); // 2. crash/broker down here → order saved, event LOST
}
```
If the app crashes between step 1 and 2, other services never learn about the order. Reversing the order is also wrong (event sent, DB save fails).

### Good code (Outbox)
```csharp
public class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}

public async Task PlaceOrderAsync(Order order)
{
    _db.Orders.Add(order);
    _db.OutboxMessages.Add(new OutboxMessage
    {
        Type = nameof(OrderPlaced),
        Payload = JsonSerializer.Serialize(new OrderPlaced(order.Id, order.Total, order.CustomerEmail))
    });
    await _db.SaveChangesAsync();   // ONE transaction: order + outbox row saved together
}

// Background worker publishes pending messages
public class OutboxPublisher : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    public OutboxPublisher(IServiceScopeFactory scopes) => _scopes = scopes;

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<OrdersDbContext>();
            var publish = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

            var pending = await db.OutboxMessages
                .Where(m => m.ProcessedAt == null)
                .OrderBy(m => m.CreatedAt)
                .Take(50)
                .ToListAsync(ct);

            foreach (var m in pending)
            {
                if (m.Type == nameof(OrderPlaced))
                    await publish.Publish(JsonSerializer.Deserialize<OrderPlaced>(m.Payload)!, ct);
                m.ProcessedAt = DateTime.UtcNow;
            }
            await db.SaveChangesAsync(ct);
            await Task.Delay(TimeSpan.FromSeconds(2), ct);
        }
    }
}
```
This is intended to provide **at-least-once** publication, so consumers must be idempotent. In production, account for a crash after broker publish but before marking the row processed, and coordinate concurrent publisher instances safely. MassTransit provides EF Core Outbox support so you do not need to hand-roll the complete mechanism.

## 4.3 Saga: choreography example (order → payment)
```
OrderService:   creates Order (Pending) → publishes OrderPlaced
PaymentService: consumes OrderPlaced → charges →
                   success: publishes PaymentCompleted
                   failure: publishes PaymentFailed
OrderService:   consumes PaymentCompleted → status Confirmed
                consumes PaymentFailed   → status Cancelled   (compensation)
```
```csharp
// PaymentService
public class OrderPlacedConsumer : IConsumer<OrderPlaced>
{
    private readonly IPaymentGateway _gateway;
    public OrderPlacedConsumer(IPaymentGateway gateway) => _gateway = gateway;

    public async Task Consume(ConsumeContext<OrderPlaced> ctx)
    {
        var ok = await _gateway.ChargeAsync(ctx.Message.OrderId, ctx.Message.Total);
        if (ok) await ctx.Publish(new PaymentCompleted(ctx.Message.OrderId));
        else    await ctx.Publish(new PaymentFailed(ctx.Message.OrderId, "Card declined"));
    }
}

// OrderService
public class PaymentFailedConsumer : IConsumer<PaymentFailed>
{
    private readonly OrdersDbContext _db;
    public PaymentFailedConsumer(OrdersDbContext db) => _db = db;

    public async Task Consume(ConsumeContext<PaymentFailed> ctx)
    {
        var order = await _db.Orders.FindAsync(ctx.Message.OrderId);
        if (order is { Status: OrderStatus.Pending })
        {
            order.Status = OrderStatus.Cancelled;   // compensating action
            await _db.SaveChangesAsync();
        }
    }
}
```

### Choreography vs Orchestration

| | Choreography | Orchestration |
|---|--------------|---------------|
| Control | Each service reacts to events | Central orchestrator drives steps |
| Coupling | Very loose | Services coupled to the orchestrator's commands |
| Visibility | Hard to see the whole flow | Whole flow in one place |
| Best for | Simple flows (2-4 steps) | Complex flows with many steps/branches |
| .NET tools | MassTransit consumers | MassTransit Saga State Machine, NServiceBus Sagas, Durable Functions, Temporal |

## 4.4 Idempotent consumer (handles duplicates)
```csharp
public async Task Consume(ConsumeContext<PaymentCompleted> ctx)
{
    var messageId = ctx.MessageId!.Value;
    if (await _db.ProcessedMessages.AnyAsync(p => p.Id == messageId)) return;   // already handled

    // Apply the business update and insert the processed-message marker
    // within the SAME database transaction. Add a UNIQUE constraint on Id.
    // Handle a concurrent duplicate insert by treating the unique-key conflict
    // as already processed, after verifying transaction outcome.
}
```

## 4.5 CQRS
**Why:** reads and writes often have different needs (writes need rules and validation; reads need speed and shapes for screens).
```csharp
// Command (changes state)
public record CreateOrderCommand(Guid CustomerId, List<OrderItemDto> Items) : IRequest<Guid>;
public class CreateOrderHandler : IRequestHandler<CreateOrderCommand, Guid>
{
    private readonly OrdersDbContext _db;
    public CreateOrderHandler(OrdersDbContext db) => _db = db;
    public async Task<Guid> Handle(CreateOrderCommand cmd, CancellationToken ct)
    {
        var order = Order.Create(cmd.CustomerId, cmd.Items);   // domain rules live here
        _db.Orders.Add(order);
        await _db.SaveChangesAsync(ct);
        return order.Id;
    }
}

// Query (read only, can use a fast, flat model or even Dapper / a read DB)
public record GetOrderSummaryQuery(Guid OrderId) : IRequest<OrderSummaryDto?>;
public class GetOrderSummaryHandler : IRequestHandler<GetOrderSummaryQuery, OrderSummaryDto?>
{
    private readonly OrdersDbContext _db;
    public GetOrderSummaryHandler(OrdersDbContext db) => _db = db;
    public Task<OrderSummaryDto?> Handle(GetOrderSummaryQuery q, CancellationToken ct) =>
        _db.Orders.AsNoTracking()
            .Where(o => o.Id == q.OrderId)
            .Select(o => new OrderSummaryDto(o.Id, o.Status.ToString(), o.Total))
            .FirstOrDefaultAsync(ct);
}
```
Simple CQRS = same DB, separate code paths. Advanced CQRS = separate read database kept in sync through events (eventual consistency).

## 4.6 Event Sourcing (intro)
Instead of storing `Balance = 70`, store events: `AccountOpened(100)`, `Withdrawn(30)`. Current state = replay events.
- **Pros:** full audit trail, can rebuild state at any point in time, natural fit for events.
- **Cons:** complex, event versioning pain, querying needs projections (read models), not needed for most apps.
- Tools: Marten (PostgreSQL), EventStoreDB.

## Where you've seen it in .NET
- EF Core `DbContext` per service, MassTransit (consumers, Outbox, Sagas), NServiceBus, Durable Functions, MediatR for CQRS, Marten and EventStoreDB for event sourcing.

## Common mistakes
- Using a shared database "just for now".
- Publishing events after commit without an outbox (lost events).
- Forgetting compensation logic (inconsistent data after failures).
- Non-idempotent consumers causing double charges.
- Using CQRS/Event Sourcing for simple CRUD (over-engineering).
- Expecting immediate consistency across services and writing UI that breaks when data is slightly stale.

## Interview Q&A
**Q: How do you handle a transaction spanning multiple services?**
A: Avoid distributed transactions. Use the **Saga pattern**: each service does a local transaction and publishes an event; failures trigger compensating transactions.

**Q: What is eventual consistency?**
A: Different services may briefly hold different views of data, but they converge once all events are processed.

**Q: What problem does the Outbox pattern solve?**
A: The dual-write problem: updating the database and publishing a message atomically. The message is saved in the same DB transaction and published later by a worker.

**Q: Outbox gives at-least-once delivery. How do you handle that?**
A: Idempotent consumers (inbox table or a deduplication key).

**Q: Orchestration vs choreography: which one when?**
A: Choreography for simple flows and max decoupling; orchestration when the flow is complex, needs clear visibility, timeouts and compensation logic in one place.

**Q: Why not use 2PC/distributed transactions?**
A: They lock resources across services, hurt availability and performance, are not supported by many brokers/NoSQL stores, and couple services tightly.

**Q: What is CQRS and when should you use it?**
A: Separating write and read models. Use it when reads and writes have very different shape/scale needs or complex domain logic. Skip it for simple CRUD.

**Q: CQRS vs Event Sourcing?**
A: Different ideas that work well together. CQRS separates reads/writes; Event Sourcing stores state as a sequence of events. You can use one without the other.

**Q: How can service A show data owned by service B without joining databases?**
A: Call B's API (and cache), or keep a **local read model** updated by B's events.

**Q: Explain CAP in simple words.**
A: When the network between nodes breaks, you must choose: stay consistent (refuse some requests) or stay available (serve possibly stale data). Most microservice systems pick availability with eventual consistency.

---

# 5. Resilience: Polly, Circuit Breaker, Retry, Idempotency

## Interview definitions
- **Resilience:** the system's ability to keep working (or recover quickly) when parts fail.
- **Timeout:** stop waiting after a set time so threads and users aren't stuck.
- **Retry:** try again after a transient failure (network blip), usually with **exponential backoff** (wait longer each time) and **jitter** (random variation).
- **Circuit Breaker:** after too many failures, "open" the circuit and fail immediately for a while, giving the broken service time to recover. States: **Closed** (normal) → **Open** (blocking) → **Half-Open** (test a few calls).
- **Bulkhead:** limit resources (threads/connections) per dependency so one slow dependency can't use up everything.
- **Fallback:** a backup response when the call fails (cached data, default value).
- **Idempotency:** doing the same operation many times has the same result as doing it once.
- **Cascading failure:** one slow/failing service causes callers to pile up and fail, spreading the outage.

## Remember This
**Analogy:** The circuit breaker is the fuse box in your home. When something keeps overloading the circuit, the fuse trips to protect the house. After a while you try the switch again (half-open).

**One-line answer:** Assume every network call can fail. Protect each call with timeout, retry with backoff, circuit breaker and (when useful) fallback, and make operations idempotent so retries are safe.

## Bad code
```csharp
// No timeout, no retry, no circuit breaker; failure bubbles to the user
var res = await _http.GetAsync("http://inventory/api/stock/" + id);
res.EnsureSuccessStatusCode();
```
```csharp
// Worse: naive infinite retry hammering a dying service
while (true)
{
    try { return await _http.GetStringAsync(url); }
    catch { }   // retries instantly, forever → retry storm
}
```

## Good code: .NET standard resilience handler (Polly under the hood)
```csharp
// NuGet: Microsoft.Extensions.Http.Resilience
builder.Services.AddHttpClient<IInventoryClient, InventoryClient>(c =>
        c.BaseAddress = new Uri("http://inventory-api:8080/"))
    .AddStandardResilienceHandler();   // rate limiter, total timeout, retry, circuit breaker, attempt timeout
```
Custom settings:
```csharp
.AddStandardResilienceHandler(o =>
{
    o.Retry.MaxRetryAttempts = 3;
    o.Retry.BackoffType = Polly.DelayBackoffType.Exponential;
    o.Retry.UseJitter = true;
    o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);
    o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(10);
    o.CircuitBreaker.FailureRatio = 0.5;
    o.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);
});
```
Direct Polly v8 pipeline (for non-HTTP code):
```csharp
var pipeline = new ResiliencePipelineBuilder()
    .AddRetry(new RetryStrategyOptions
    {
        MaxRetryAttempts = 3,
        BackoffType = DelayBackoffType.Exponential,
        UseJitter = true,
        Delay = TimeSpan.FromMilliseconds(200)
    })
    .AddTimeout(TimeSpan.FromSeconds(5))
    .Build();

await pipeline.ExecuteAsync(async ct => await CallSomethingAsync(ct), cancellationToken);
```
Fallback example:
```csharp
try { return await _inventory.GetStockAsync(id, ct); }
catch (BrokenCircuitException) { return _cache.GetLastKnownStock(id); }   // degrade gracefully
```

## Idempotency for APIs
Retries can cause duplicates (customer charged twice). Fix: client sends an **idempotency key**; server stores the result per key.
```csharp
app.MapPost("/payments", async (HttpRequest req, PaymentRequest body, PaymentsDb db) =>
{
    var key = req.Headers["Idempotency-Key"].ToString();
    if (string.IsNullOrEmpty(key)) return Results.BadRequest("Idempotency-Key header required");

    var existing = await db.IdempotencyRecords.FindAsync(key);
    if (existing is not null) return Results.Ok(existing.Response);   // same result, no second charge

    var result = await ChargeAsync(body);
    db.IdempotencyRecords.Add(new IdempotencyRecord { Key = key, Response = result });
    await db.SaveChangesAsync();
    return Results.Ok(result);
});
```
Naturally idempotent: `PUT`, `DELETE`, "set status = Paid". Not idempotent: `POST /charge`, "add 10 to balance" (unless you add a key).

## Where you've seen it in .NET
- **Polly**, `Microsoft.Extensions.Http.Resilience`, `HttpClient` timeouts, MassTransit retry/redelivery/circuit-breaker middleware, `CancellationToken`.

## Common mistakes
- Retrying non-idempotent operations without an idempotency key.
- Retrying on 4xx errors (the request is wrong, retrying won't help). Retry only transient errors (timeouts, 5xx, 429).
- Retry without backoff/jitter (many clients retry together and crash the service).
- Retry inside retry (client retries + gateway retries + service retries = multiplied load).
- No timeouts (default `HttpClient` timeout is 100 seconds, which is too long).
- Circuit breaker without monitoring/alerts.

## Interview Q&A
**Q: What is a circuit breaker?**
A: A guard that stops calling a failing service after a failure threshold, fails fast, and periodically tests if the service recovered (Closed → Open → Half-Open).

**Q: Why exponential backoff with jitter?**
A: Backoff gives the service time to recover; jitter spreads out retries so clients don't all retry at the same moment.

**Q: What is the bulkhead pattern?**
A: Isolating resources (like limited concurrent calls per dependency) so a failure in one part doesn't sink the whole system, like watertight compartments in a ship.

**Q: What is idempotency and why does it matter?**
A: Repeating a request gives the same effect as sending it once. It's required because retries and at-least-once messaging cause duplicates.

**Q: Which HTTP methods are idempotent?**
A: GET, PUT, DELETE, HEAD, OPTIONS are idempotent by definition. POST and PATCH usually are not.

**Q: How do you avoid cascading failures?**
A: Timeouts, circuit breakers, bulkheads, async messaging, fallbacks and load shedding (rate limiting).

**Q: What is graceful degradation?**
A: When a dependency fails, the app keeps the core feature working with reduced functionality (e.g. show recommendations from cache or hide them).

---

# 6. Authentication and Authorization Across Services

## Interview definitions
- **Authentication (AuthN):** proving *who you are*.
- **Authorization (AuthZ):** deciding *what you are allowed to do*.
- **JWT (JSON Web Token):** a signed token containing claims (user id, roles, expiry). Three parts: header.payload.signature. Services verify the signature without calling the auth server.
- **OAuth 2.0:** a framework for **delegated authorization**: an app gets a limited access token to call APIs on behalf of a user (or itself).
- **OpenID Connect (OIDC):** a layer on top of OAuth 2.0 that adds **authentication** (an ID token saying who the user is).
- **Identity Provider (IdP):** the server that issues tokens (Microsoft Entra ID / Azure AD, Keycloak, Duende IdentityServer, Auth0).
- **Access token:** short-lived token used to call APIs. **Refresh token:** long-lived token used to get new access tokens.
- **Client Credentials flow:** a service gets a token for **itself** (machine-to-machine), with no user.
- **Token propagation:** forwarding the user's token from one service to the next.
- **Zero trust:** don't trust a call just because it's inside the network; verify every call.

## Remember This
**Analogy:** A JWT is a concert wristband checked at each stage entrance. Staff don't phone the ticket office each time; they check the band is genuine (signature) and valid (not expired).

**One-line answer:** Users log in once with an identity provider, get a JWT, and every service validates that token itself; services calling each other either forward the user's token or use their own client-credentials token.

## Bad design
- Each service has its own login and password table.
- Services trust any request coming from "inside" the network.
- Secrets/signing keys hard-coded in `appsettings.json`.
- Long-lived tokens (days) with no way to revoke.

## Good code: validating JWT in every service
```csharp
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o =>
    {
        o.Authority = "https://login.mycompany.com";   // IdP; keys fetched automatically
        o.Audience  = "orders-api";
    });

builder.Services.AddAuthorization(o =>
    o.AddPolicy("CanRefund", p => p.RequireClaim("scope", "orders.refund")));

app.UseAuthentication();
app.UseAuthorization();

app.MapPost("/orders/{id}/refund", (Guid id) => Results.Ok())
   .RequireAuthorization("CanRefund");
```

## Token propagation (forward the caller's token)
```csharp
public class TokenForwardingHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _ctx;
    public TokenForwardingHandler(IHttpContextAccessor ctx) => _ctx = ctx;

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
    {
        var auth = _ctx.HttpContext?.Request.Headers.Authorization.ToString();
        if (!string.IsNullOrEmpty(auth))
            req.Headers.TryAddWithoutValidation("Authorization", auth);
        return base.SendAsync(req, ct);
    }
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddTransient<TokenForwardingHandler>();
builder.Services.AddHttpClient<IInventoryClient, InventoryClient>()
    .AddHttpMessageHandler<TokenForwardingHandler>();
```
For background jobs or system calls (no user), use the **client credentials** flow to get the service's own token.

## Typical flow
```
User → Login at IdP → gets JWT
User → Gateway (JWT) → validates JWT → Order Service (JWT forwarded) → Payment Service
```
Where to validate: at the gateway **and** in each service (defence in depth).

## Where you've seen it in .NET
- `Microsoft.AspNetCore.Authentication.JwtBearer`, `[Authorize]`, policy-based authorization, Microsoft Entra ID, Duende IdentityServer, Keycloak, `DelegatingHandler`.

## Common mistakes
- Only checking auth at the gateway, with services open inside the network.
- Putting sensitive data in the JWT payload (it's **encoded, not encrypted**; anyone can read it).
- Very long token lifetimes; no refresh strategy.
- Not validating `audience`/`issuer`/expiry.
- Storing tokens in `localStorage` in browser apps (XSS risk); prefer secure cookies or BFF pattern.

## Interview Q&A
**Q: OAuth2 vs OpenID Connect?**
A: OAuth2 is about *authorization* (access to APIs). OIDC adds *authentication* (who the user is) with an ID token.

**Q: How do services verify a JWT without calling the auth server?**
A: They check the signature using the IdP's public keys (JWKS), plus issuer, audience and expiry.

**Q: How does one service call another on behalf of a user?**
A: Forward the access token, or exchange it for a new one (token exchange / on-behalf-of flow).

**Q: How does service-to-service auth work without a user?**
A: Client Credentials flow, or mutual TLS (mTLS) inside a service mesh.

**Q: Are JWTs encrypted?**
A: No, normally only signed. Don't put secrets in them.

**Q: How do you revoke a JWT?**
A: Keep access tokens short-lived (5-15 min) and revoke refresh tokens; for emergencies use a deny list or key rotation.

**Q: Authentication at the gateway only: is it enough?**
A: No. Use defence in depth: validate in the gateway and each service (zero trust).

---

# 7. Observability: Logging, Correlation ID, Tracing, Metrics, Health Checks

## Interview definitions
- **Observability:** being able to understand what's happening inside a system from its outputs. The three pillars: **Logs, Metrics, Traces**.
- **Structured logging:** logs as key-value data (JSON), not plain text, so you can search and filter (Serilog, `ILogger` message templates).
- **Correlation ID:** a unique ID attached to a request and passed through all services so you can find all logs for one user request.
- **Distributed tracing:** following one request across services as a **trace** made of **spans** (one span per operation), with timings.
- **Metrics:** numbers over time (requests per second, error rate, latency, CPU).
- **OpenTelemetry (OTel):** the vendor-neutral standard and SDK for generating traces, metrics and logs.
- **Health check:** an endpoint reporting if a service is OK. **Liveness** = "is the process alive?"; **Readiness** = "is it ready to receive traffic (DB connected, etc.)?"

## Remember This
**Analogy:** A correlation ID is the tracking number on a parcel. Every depot (service) scans it, so you can follow the parcel's whole journey.

**One-line answer:** In microservices you can't debug by reading one log file, so you need structured logs with a correlation ID, distributed traces, metrics and health checks, all in a central place.

## Bad code
```csharp
Console.WriteLine("Error happened " + ex.Message);   // plain text, no context, lost when container dies
_logger.LogInformation($"Order {id} for {email}");    // string interpolation: not searchable/structured, may leak PII
```

## Good code: structured logging
```csharp
_logger.LogInformation("Order {OrderId} placed for customer {CustomerId}, total {Total}",
    order.Id, order.CustomerId, order.Total);

_logger.LogError(ex, "Payment failed for order {OrderId}", orderId);
```
Serilog to console (JSON) so container logs can be collected centrally:
```csharp
builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console(new Serilog.Formatting.Compact.CompactJsonFormatter()));
```

## Correlation ID middleware
```csharp
public class CorrelationIdMiddleware
{
    private const string Header = "X-Correlation-Id";
    private readonly RequestDelegate _next;
    public CorrelationIdMiddleware(RequestDelegate next) => _next = next;

    public async Task Invoke(HttpContext ctx)
    {
        var id = ctx.Request.Headers[Header].FirstOrDefault() ?? Guid.NewGuid().ToString();
        ctx.Response.Headers[Header] = id;
        using (Serilog.Context.LogContext.PushProperty("CorrelationId", id))
            await _next(ctx);
    }
}
// app.UseMiddleware<CorrelationIdMiddleware>();
// Forward the same header on outgoing HttpClient calls (via a DelegatingHandler) and in message headers.
```
(OpenTelemetry's trace ID does much of this automatically, but correlation IDs are still a common interview topic.)

## Distributed tracing and metrics with OpenTelemetry
```csharp
// NuGet: OpenTelemetry.Extensions.Hosting, OpenTelemetry.Instrumentation.AspNetCore,
//        OpenTelemetry.Instrumentation.Http, OpenTelemetry.Exporter.OpenTelemetryProtocol
builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService("order-service"))
    .WithTracing(t => t
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSource("MassTransit")
        .AddOtlpExporter())               // to Jaeger / Tempo / Azure Monitor / Grafana
    .WithMetrics(m => m
        .AddAspNetCoreInstrumentation()
        .AddRuntimeInstrumentation()
        .AddOtlpExporter());
```
A trace looks like:
```
Trace 8f3a...  (total 420 ms)
 ├─ Gateway        POST /orders          420 ms
 │   └─ OrderService  PlaceOrder         390 ms
 │       ├─ DB insert                     30 ms
 │       └─ PaymentService Charge        300 ms  ← the slow part
```

## Health checks
```csharp
builder.Services.AddHealthChecks()
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: new[] { "live" })
    .AddDbContextCheck<OrdersDbContext>(tags: new[] { "ready" });   // Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore

app.MapHealthChecks("/health/live",  new HealthCheckOptions { Predicate = c => c.Tags.Contains("live") });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = c => c.Tags.Contains("ready") });
```
Kubernetes uses `livenessProbe` (restart if failing) and `readinessProbe` (stop sending traffic if failing).

## Where you've seen it in .NET
- `ILogger<T>`, Serilog, OpenTelemetry, Application Insights, Grafana + Prometheus + Loki + Tempo, ELK/Elastic, Seq, Jaeger, `IHealthCheck`.

## Common mistakes
- Plain-text logs per container with no central log store.
- No correlation/trace ID, making cross-service debugging nearly impossible.
- Logging secrets, tokens or personal data.
- Only checking "is the app up" in health checks, not dependencies (readiness).
- Making liveness depend on the DB (a DB blip then restarts every pod).

## Interview Q&A
**Q: What are the three pillars of observability?**
A: Logs (what happened), metrics (how much/how fast), traces (the path of a request across services).

**Q: What is a correlation ID?**
A: A unique ID passed through every service for a request so all related logs can be found together.

**Q: What is distributed tracing?**
A: Tracking one request across many services as a trace made of spans, showing the path and time spent in each service.

**Q: Logging vs monitoring vs tracing?**
A: Logging records events; monitoring (metrics + alerts) watches system health over time; tracing follows a single request's path.

**Q: Liveness vs readiness probe?**
A: Liveness: restart the container if it's stuck. Readiness: remove it from load balancing until it's ready (e.g. DB reachable).

**Q: What is OpenTelemetry?**
A: A vendor-neutral standard and SDK for collecting traces, metrics and logs, so you can switch backends without changing app code.

**Q: How do you trace across a message broker?**
A: Pass the trace context in message headers (MassTransit and OTel instrumentation do this) so the consumer span links to the producer span.

---

# 8. Docker, Docker Compose and Kubernetes Basics

## Interview definitions
- **Container:** a lightweight, isolated package that includes your app and everything it needs to run. It shares the host OS kernel.
- **Image:** a read-only template used to create containers. **Container** = a running instance of an image.
- **Dockerfile:** a recipe (text file) to build an image.
- **Docker Compose:** a tool to define and run multi-container apps with one YAML file.
- **Container registry:** a store for images (Docker Hub, Azure Container Registry, GitHub Container Registry).
- **Kubernetes (K8s):** a platform that runs, scales, heals and updates containers across many machines.
- **Pod:** the smallest unit in K8s: one or more containers sharing network and storage.
- **Deployment:** declares how many pod replicas you want and handles rolling updates.
- **Service (K8s):** a stable name/IP that load-balances to a set of pods.
- **Ingress:** routes external HTTP traffic into Services (like a gateway).
- **ConfigMap / Secret:** configuration and sensitive data injected into pods.
- **Namespace:** a logical group/partition in a cluster.
- **Helm:** package manager for K8s manifests.
- **Service mesh (Istio, Linkerd):** infrastructure layer handling service-to-service traffic (mTLS, retries, tracing) via sidecar proxies.

## Remember This
**Analogy:** A container is a shipping container: same box shape regardless of what's inside, so any ship (server) can carry it. Kubernetes is the port manager: it decides where boxes go, replaces damaged ones and adds more when traffic grows.

**One-line answer:** Docker packages each service so it runs the same everywhere; Compose runs them together locally; Kubernetes runs them in production with scaling, self-healing and rolling updates.

## Dockerfile (multi-stage build)
```dockerfile
# Build stage: has the SDK (big)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["OrderService/OrderService.csproj", "OrderService/"]
RUN dotnet restore "OrderService/OrderService.csproj"      # cached layer if csproj unchanged
COPY . .
RUN dotnet publish "OrderService/OrderService.csproj" -c Release -o /app/publish

# Runtime stage: only the runtime (small)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
USER app                                                    # don't run as root
EXPOSE 8080
ENTRYPOINT ["dotnet", "OrderService.dll"]
```
(Use the .NET version your project targets.) Tips: add a `.dockerignore` (bin, obj, .git), order layers so rarely changing steps come first, never bake secrets into images.

## Bad vs good
- **Bad:** one `latest` image with SDK + source + secrets inside; run as root; DB connection string hard-coded.
- **Good:** multi-stage small image, pinned version tags, non-root user, config from environment variables.

## Docker Compose (run everything locally)
```yaml
services:
  gateway:
    build: { context: ., dockerfile: Gateway/Dockerfile }
    ports: ["5000:8080"]
    depends_on: [orders-api, payments-api]

  orders-api:
    build: { context: ., dockerfile: OrderService/Dockerfile }
    environment:
      ConnectionStrings__OrdersDb: "Host=orders-db;Database=orders;Username=postgres;Password=postgres"
      RabbitMq__Host: rabbitmq
    depends_on:
      orders-db: { condition: service_healthy }
      rabbitmq:  { condition: service_healthy }

  payments-api:
    build: { context: ., dockerfile: PaymentService/Dockerfile }
    environment:
      RabbitMq__Host: rabbitmq
    depends_on:
      rabbitmq: { condition: service_healthy }

  orders-db:
    image: postgres:16
    environment: { POSTGRES_PASSWORD: postgres, POSTGRES_DB: orders }
    volumes: [orders-data:/var/lib/postgresql/data]
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres -d orders"]
      interval: 5s
      timeout: 3s
      retries: 10

  rabbitmq:
    image: rabbitmq:3-management
    ports: ["15672:15672"]        # management UI
    healthcheck:
      test: ["CMD", "rabbitmq-diagnostics", "-q", "ping"]
      interval: 10s
      timeout: 5s
      retries: 5

volumes:
  orders-data:
```
Notes: services reach each other by **service name** (`orders-db`, `rabbitmq`); `__` in env variable names maps to `:` in .NET config (`ConnectionStrings:OrdersDb`). Run with `docker compose up --build`.

## Kubernetes basics (conceptual, with a minimal example)
```yaml
apiVersion: apps/v1
kind: Deployment
metadata: { name: orders-api }
spec:
  replicas: 3
  selector: { matchLabels: { app: orders-api } }
  template:
    metadata: { labels: { app: orders-api } }
    spec:
      containers:
        - name: orders-api
          image: myregistry.azurecr.io/orders-api:1.0.3
          ports: [{ containerPort: 8080 }]
          env:
            - name: ConnectionStrings__OrdersDb
              valueFrom: { secretKeyRef: { name: orders-secrets, key: db } }
          resources:
            requests: { cpu: "100m", memory: "128Mi" }
            limits:   { cpu: "500m", memory: "256Mi" }
          livenessProbe:  { httpGet: { path: /health/live,  port: 8080 } }
          readinessProbe: { httpGet: { path: /health/ready, port: 8080 } }
---
apiVersion: v1
kind: Service
metadata: { name: orders-api }
spec:
  selector: { app: orders-api }
  ports: [{ port: 80, targetPort: 8080 }]
```
Key ideas: **declarative** (you describe the desired state; K8s makes it so), **self-healing** (crashed pods are restarted), **scaling** (`kubectl scale` or the Horizontal Pod Autoscaler), **rolling updates** and rollbacks.

| K8s object | Purpose |
|------------|---------|
| Pod | Runs your container(s) |
| Deployment | Keeps N replicas, rolling updates |
| Service | Stable address + load balancing |
| Ingress | External HTTP entry, routing |
| ConfigMap / Secret | Config / sensitive config |
| HPA | Auto-scale based on CPU/metrics |
| StatefulSet | For stateful apps (databases) |

## Where you've seen it in .NET
- Visual Studio "Add Container Support", `dotnet publish /t:PublishContainer`, .NET Aspire, Azure Container Apps / AKS, Azure Container Registry, GitHub Actions/Azure DevOps pipelines building images.

## Common mistakes
- Storing state inside a container (it's disposable; use volumes or external storage).
- Secrets inside images or in Git.
- Using the `latest` tag in production.
- Running as root; huge images.
- Not setting resource limits or health probes in K8s.
- Starting K8s for a 2-service app (use Compose or Container Apps first).

## Interview Q&A
**Q: Container vs virtual machine?**
A: A VM virtualizes hardware and runs a full OS (heavy, slow start). A container shares the host kernel and isolates just the process (light, starts in seconds).

**Q: Image vs container?**
A: Image is the blueprint; container is a running instance of it.

**Q: What is a multi-stage build and why use it?**
A: One Dockerfile with a build stage (SDK) and a runtime stage (runtime only), giving much smaller and safer final images.

**Q: What does Docker Compose do?**
A: Defines and starts multiple containers (services, DB, broker) and their networks/volumes with one command; ideal for local development.

**Q: Pod vs Deployment vs Service?**
A: Pod runs containers; Deployment manages pod replicas and updates; Service gives a stable address and load balancing to the pods.

**Q: How does Kubernetes do a rolling update?**
A: It starts new pods with the new version gradually, waits until they're ready, and stops old pods, keeping the app available. Roll back with `kubectl rollout undo`.

**Q: How do you scale a service?**
A: Increase replicas manually or use the Horizontal Pod Autoscaler to scale on CPU/memory/custom metrics. Services must be **stateless** to scale easily.

**Q: What is a sidecar?**
A: A helper container in the same pod (e.g. log shipper, service-mesh proxy).

**Q: When is Kubernetes overkill?**
A: Small systems, small teams, few services; Docker Compose or a managed platform (Azure Container Apps, App Service) is simpler.

---

# 9. Testing and Deployment

## Interview definitions
- **Unit test:** tests one class/method in isolation (fast, many).
- **Integration test:** tests a service with real parts (DB, broker, HTTP pipeline).
- **Contract test:** checks that a consumer and a provider agree on the API/message shape, without running both end-to-end (tool: **Pact**).
- **End-to-end (E2E) test:** tests a complete flow across all services (slow, few).
- **Testcontainers:** a library that starts real Docker containers (Postgres, RabbitMQ) for tests.
- **CI/CD:** Continuous Integration (build + test on every push) and Continuous Delivery/Deployment (automatically release).
- **Blue/Green deployment:** two identical environments; deploy to idle (green), then switch traffic from blue to green. Instant rollback.
- **Canary release:** send a small percentage of traffic to the new version first, then increase.
- **Rolling update:** replace instances gradually.
- **Feature flag:** turn a feature on/off at runtime without redeploying.
- **API versioning:** supporting old and new API versions at the same time (`/v1/orders`, `/v2/orders`).
- **Backward compatibility:** new versions keep working with old clients/consumers.

## Remember This
**Analogy (contract test):** Two companies agree on a form layout. Each tests its own side against the form; they don't need to meet every time to check it still fits.

**One-line answer:** Test most at the unit level, test each service with real dependencies via integration tests, protect service boundaries with contract tests, keep E2E tests few, and deploy with small, reversible steps (rolling, blue/green, canary).

## Test pyramid
```
        /\       E2E (few, slow)
       /  \      Contract tests
      /----\     Integration tests (per service, Testcontainers)
     /------\    Unit tests (many, fast)
```

## Integration test with WebApplicationFactory
```csharp
public class OrdersApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;
    public OrdersApiTests(WebApplicationFactory<Program> factory)
    {
        _client = factory.WithWebHostBuilder(b => b.ConfigureServices(s =>
        {
            // replace the real payment client with a fake
            s.RemoveAll<IPaymentClient>();
            s.AddSingleton<IPaymentClient, FakePaymentClient>();
        })).CreateClient();
    }

    [Fact]
    public async Task PostOrder_ReturnsCreated()
    {
        var res = await _client.PostAsJsonAsync("/orders", new { customerId = Guid.NewGuid(), items = new[] { new { productId = Guid.NewGuid(), qty = 1 } } });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
    }
}
```
Use **Testcontainers** to run a real PostgreSQL/RabbitMQ in tests instead of in-memory fakes that behave differently.

## Deployment strategies

| Strategy | How | Pros | Cons |
|----------|-----|------|------|
| Rolling | Replace instances gradually | No downtime, simple | Two versions live briefly |
| Blue/Green | Two environments, switch traffic | Instant rollback | Double infrastructure |
| Canary | Small % of users first | Lowest risk, real feedback | Needs good monitoring/routing |
| Recreate | Stop old, start new | Simplest | Downtime |

## Backward-compatible changes (safe to deploy independently)
- Add new optional fields; don't remove or rename existing ones.
- Keep old API versions until all clients move.
- For database changes use **expand/contract**: add the new column → deploy code that writes both → migrate data → remove the old column later.

## CI/CD pipeline per service (typical)
`push → restore/build → unit tests → integration tests → build Docker image → push to registry → deploy to dev → smoke tests → deploy to prod (rolling/canary)`

## Where you've seen it in .NET
- xUnit, `WebApplicationFactory<T>`, Testcontainers for .NET, Pact.NET, GitHub Actions / Azure DevOps, `Asp.Versioning` for API versions, feature management (`Microsoft.FeatureManagement`).

## Common mistakes
- Relying mostly on slow E2E tests.
- Changing a message/API contract in a breaking way and deploying services separately.
- Deploying all services together on a schedule (that's a distributed monolith habit).
- No automated rollback plan.
- Testing with in-memory DB providers that hide real SQL behaviour.

## Interview Q&A
**Q: How do you test microservices?**
A: Many unit tests, integration tests per service with real dependencies (Testcontainers), contract tests between services, and a few E2E smoke tests.

**Q: What is contract testing and why?**
A: It verifies that provider and consumer agree on request/response (or message) shape. It catches breaking changes early without running the whole system.

**Q: Blue/green vs canary?**
A: Blue/green switches all traffic at once between two environments (fast rollback). Canary shifts traffic gradually to the new version to limit risk.

**Q: How do you version APIs?**
A: URL (`/v1/`), header, or query string; keep old versions working until clients migrate; prefer additive, backward-compatible changes.

**Q: How do you change a database schema without downtime?**
A: Expand/contract: add new structures first, support both old and new code, migrate data, then remove the old.

**Q: What is a feature flag?**
A: A runtime switch that enables/disables a feature, so you can deploy code dark and release it later or roll back instantly.

---

# 10. Scenario Questions and Design Practice

## Quick definitions to remember (rapid-fire)
- **Microservices:** small independent services, each owning one business capability and its data.
- **Saga:** chain of local transactions with compensations instead of distributed transactions.
- **Outbox:** write DB change + message in one transaction, publish later.
- **Circuit breaker:** fail fast after repeated failures; test recovery later.
- **API Gateway:** single entry point doing routing and cross-cutting concerns.
- **Idempotency:** repeating an operation gives the same result as doing it once.
- **Eventual consistency:** data converges after a short delay.
- **CQRS:** separate write and read models.
- **Service discovery:** finding service addresses dynamically.
- **Observability:** understanding the system from logs, metrics and traces.

## Scenario questions with answers

**1. An order is placed but the payment fails. How do you keep data consistent?**
Use a Saga. Order is created as `Pending`, `PaymentFailed` event triggers a compensating action (cancel the order, release stock). No distributed transaction.

**2. The notification service is down. Should placing an order fail?**
No. Publish `OrderPlaced` through a broker; the notification service processes it when it recovers. Use a dead-letter queue for poison messages.

**3. The Payment service is slow and requests are piling up in Order service. What do you do?**
Add timeouts, retries with backoff and jitter, a circuit breaker and (if possible) a fallback; consider making the flow async. Check metrics/traces to confirm the bottleneck.

**4. How do you avoid charging a customer twice when a request is retried?**
Idempotency key on the payment request, stored with its result; also idempotent message consumers.

**5. Service A needs product names owned by service B. Avoid cross-service DB access.**
Call B's API (with caching) or maintain a local read model in A, updated by B's `ProductChanged` events.

**6. You publish an event after saving to the DB and sometimes the event is lost. Why and how to fix?**
Dual-write problem (crash between DB commit and publish). Use the Transactional Outbox.

**7. How do you secure communication between services?**
JWT validation in each service, token propagation or client credentials, TLS everywhere (mTLS in a mesh), secrets in Key Vault, least-privilege scopes.

**8. A user complains "my order is slow" and the request goes through 5 services. How do you investigate?**
Use the trace ID/correlation ID in your tracing tool (Jaeger/App Insights) to see the span timings and find the slow service; then check its logs and metrics.

**9. How would you deploy a risky change to the Order service?**
Backward-compatible change, behind a feature flag, canary release with monitoring and automatic rollback; use expand/contract for DB changes.

**10. When would you choose a monolith instead?**
Small team, early product, unclear domain, simple scaling needs, no DevOps maturity. Start with a modular monolith and extract services when needed.

**11. How do you split an existing monolith?**
Strangler Fig pattern: put a gateway in front, extract one capability at a time into a new service, route that path to the new service, repeat, and finally retire the old code.

**12. How do you handle shared code between services?**
Share only contracts (message/DTO packages) and small stable libraries. Don't share business logic or domain models; that couples services.

**13. How do you maintain ordering of events?**
Use partition keys (Kafka) or single-consumer queues; design consumers to tolerate out-of-order and duplicate events (versions/timestamps).

**14. How do you scale a service?**
Keep it stateless, run more replicas behind a load balancer (HPA in Kubernetes), scale the database/broker separately, cache read-heavy data.

## Design practice: E-commerce checkout

**Requirements:** customer places an order; stock is reserved; payment is charged; order confirmed; email sent; if payment fails, stock released and order cancelled.

**Services:** Gateway (YARP), OrderService, InventoryService, PaymentService, NotificationService. Each with its own DB; RabbitMQ as the broker.

**Flow (choreography Saga):**
```
1. Client → Gateway → OrderService: POST /orders  (JWT validated)
2. OrderService: save Order(Pending) + Outbox(OrderPlaced) in ONE transaction
3. Outbox worker publishes OrderPlaced
4. InventoryService: reserve stock → publishes StockReserved (or StockFailed)
5. PaymentService: on StockReserved → charge (idempotency key = OrderId)
      → PaymentCompleted  or  PaymentFailed
6. OrderService: PaymentCompleted → Confirmed → publishes OrderConfirmed
                 PaymentFailed    → Cancelled
7. InventoryService: on PaymentFailed/OrderCancelled → release stock (compensation)
8. NotificationService: on OrderConfirmed / OrderCancelled → email
```
**Cross-cutting design:**
- Resilience: Polly on any sync calls, retry + dead-letter on consumers.
- Idempotent consumers (inbox table) in every service.
- Observability: OpenTelemetry traces + correlation ID + health checks.
- Security: JWT at gateway and services; secrets in env/Key Vault.
- Deployment: Docker per service, Compose locally, Kubernetes/Container Apps in production.

**Trade-offs to mention in an interview:** eventual consistency means the order shows "Pending" for a moment; choreography is simple but the flow is spread across services (switch to orchestration if it grows); extra operational cost compared to a monolith.

---

# Mini Project Guide (3-4 hours)

**Goal:** Orders, Payments and Notifications services + YARP gateway + RabbitMQ, run with Docker Compose.

**Suggested structure**
```
Microservices.Demo/
  Gateway/              (YARP)
  OrderService/         (Web API, EF Core, Outbox, PaymentFailed consumer)
  PaymentService/       (Web API/Worker, OrderPlaced consumer, idempotency)
  NotificationService/  (Worker, OrderConfirmed consumer)
  Contracts/            (shared events: OrderPlaced, PaymentCompleted, PaymentFailed, OrderConfirmed)
  docker-compose.yml
```

**Steps**
1. (30 min) Create projects and the `Contracts` library. Run RabbitMQ with Compose.
2. (60 min) OrderService: `POST /orders` saves the order + outbox message; MassTransit publishes `OrderPlaced`.
3. (45 min) PaymentService: consumes `OrderPlaced`, simulates success/failure, publishes the result; make it idempotent.
4. (30 min) OrderService consumes `PaymentCompleted/PaymentFailed` and updates the status (compensation).
5. (20 min) NotificationService logs "email sent" on `OrderConfirmed`.
6. (30 min) Gateway with YARP routes; add `AddStandardResilienceHandler` to any HttpClient you use; add health checks.
7. (20 min) Dockerfiles + `docker-compose.yml`; run `docker compose up --build`.
8. (15 min, optional) Add OpenTelemetry + Jaeger container and view a trace.

**Test it:** place an order → see `Pending` → `Confirmed`. Force a payment failure → see `Cancelled`. Stop NotificationService, place an order, restart it, and watch the queued message get processed.

**Interview story to prepare:** "I built an order flow with a choreography Saga, outbox for reliable events, idempotent consumers, a YARP gateway, resilience policies and Docker Compose."

---

# Final Cheat-Sheet

| Problem | Pattern / Tool |
|---------|----------------|
| Many clients, many services | API Gateway / BFF (YARP) |
| Cross-service transaction | Saga (choreography/orchestration) |
| Lost events after DB commit | Transactional Outbox |
| Duplicate messages | Idempotent consumer / Inbox |
| Slow/failing dependency | Timeout, retry + backoff, circuit breaker, bulkhead |
| Read and write needs differ | CQRS |
| Need audit/history of changes | Event Sourcing |
| Find service addresses | Service discovery (DNS/K8s/Consul) |
| Trace a request across services | Correlation ID + OpenTelemetry |
| Migrate a monolith gradually | Strangler Fig |
| Safe releases | Rolling, blue/green, canary, feature flags |
| Verify service agreements | Contract testing (Pact) |

## Last-day revision checklist
- [ ] Define microservices, bounded context, distributed monolith
- [ ] Sync vs async; REST vs gRPC; RabbitMQ vs Kafka
- [ ] Saga (both styles), Outbox, idempotency, eventual consistency, CAP
- [ ] Circuit breaker states, retry with backoff + jitter
- [ ] JWT flow, OAuth2 vs OIDC, token propagation
- [ ] Logs / metrics / traces, correlation ID, liveness vs readiness
- [ ] Dockerfile multi-stage, Compose, K8s Pod/Deployment/Service
- [ ] Test pyramid, contract tests, deployment strategies
- [ ] Be ready to draw the e-commerce checkout flow
---

# 11. Senior-Level Topics You Should Also Prepare

These topics are commonly used to distinguish someone who knows definitions from someone who understands production microservices. Learn the problem each pattern solves, when it is useful, and what new complexity it introduces.

## 11.1 Domain model: Entity, Value Object, Aggregate and Domain Event

- **Entity:** an object identified by a stable identity. Two `Order` objects with the same `OrderId` represent the same order even if their other properties change.
- **Value Object:** an object defined by its values rather than identity. For example, `Money(100, "INR")` or an address. Prefer immutable value objects.
- **Aggregate:** a cluster of domain objects treated as one consistency boundary. Changes to the aggregate should go through its root.
- **Aggregate Root:** the only object through which external code should modify an aggregate. For example, `Order` may be the root and `OrderItem` may be inside it.
- **Domain Event:** an in-process statement that something meaningful happened in the domain, such as `OrderSubmitted`.
- **Integration Event:** a message published to communicate a completed business fact to another service, such as `OrderPlacedIntegrationEvent`.

**Interview answer – What is an aggregate root?**
An aggregate is a group of related domain objects that must maintain business rules together. The aggregate root is the entry point for modifying that group. For example, an Order can be the aggregate root, while OrderItems belong to it. Other parts of the application should call methods on Order, such as `AddItem` or `Confirm`, rather than directly changing an OrderItem. This helps protect invariants and keeps consistency rules inside the domain boundary.

**Interview answer – Domain event vs integration event?**
A domain event represents something important that happened inside a bounded context. It is usually an internal domain-model concept. An integration event is an external contract published so other services can react. I would not automatically expose my internal domain event as a public message because internal domain models can change independently. Instead, I map the domain event to a stable integration-event contract, typically through an outbox.

## 11.2 Strangler Fig pattern and monolith migration

The Strangler Fig pattern is a gradual migration approach. Rather than rewriting the entire monolith, place a routing layer in front of it and move one business capability at a time into a new service.

Typical steps:
1. Identify a capability with a clear boundary, such as Notifications or Product Catalogue.
2. Define its API and data ownership.
3. Implement the capability in a new service.
4. Route the relevant traffic to the new service through a gateway or proxy.
5. Migrate data and stop the monolith from owning that capability.
6. Monitor the new service, then repeat for another capability.

**Interview answer – How would you break a monolith into microservices?**
I would not start by splitting controllers or creating one service per database table. I would first understand the business domains and identify a capability with a clear boundary and manageable dependencies. I would extract it incrementally using the Strangler Fig approach, route traffic gradually, establish independent data ownership, and add monitoring and rollback options. I would avoid a big-bang rewrite because it increases delivery risk and makes it difficult to compare behaviour with the existing system.

## 11.3 Caching and Redis

- **Cache-aside:** the application checks the cache first. On a miss, it reads from the database and places the result in the cache.
- **Write-through:** the application writes to the cache and the cache layer also updates the backing store.
- **Write-behind:** the cache accepts the write and persists it later. This can improve throughput but introduces data-loss and consistency risks if not designed carefully.
- **TTL:** time to live; how long a cache entry remains valid.
- **Cache invalidation:** removing or refreshing stale entries after underlying data changes.
- **Distributed cache:** a cache shared by multiple service instances, commonly Redis.

**Interview answer – How would you use Redis in a microservices system?**
I would use Redis for data that is read frequently and can tolerate a defined amount of staleness, such as product details or reference data. With cache-aside, the service checks Redis, loads from its own database on a cache miss, and then stores the result with a suitable TTL. I would define an invalidation strategy when data changes and avoid treating the cache as the source of truth. I would also consider cache stampedes, hot keys, memory limits, and what the service should do if Redis is unavailable.

**Important trade-off:** caching improves latency and reduces database load, but it creates another copy of data that can become stale. State the acceptable staleness and invalidation strategy in an interview.

## 11.4 Rate limiting, throttling and load shedding

- **Rate limiting:** restricts how many requests a client can make in a time window.
- **Throttling:** slows or rejects traffic when a system or dependency is under pressure.
- **Load shedding:** deliberately rejects lower-priority work to protect critical functionality.
- Common algorithms include fixed window, sliding window, token bucket and concurrency limiting.

**Interview answer – How do you protect an API from excessive traffic?**
I would apply rate limits based on the client, user, API key or tenant, and return HTTP 429 when the limit is exceeded. For expensive endpoints I may also use concurrency limits. I would set limits based on capacity and business priority, expose rate-limit metrics, and make sure multiple application instances share state if a globally consistent limit is required. Rate limiting at the gateway is useful, but sensitive services may also need their own protection.

## 11.5 Message ordering, retries, poison messages and backpressure

- **Ordering:** many brokers only guarantee ordering within a queue, partition or session—not across the entire system.
- **Partition key:** a key used to route related Kafka events to the same partition, preserving order for that key.
- **Poison message:** a message that repeatedly fails because of invalid data or a persistent processing problem.
- **Dead-letter queue (DLQ):** a place to isolate messages that cannot be processed successfully after configured attempts or expiry.
- **Backpressure:** a mechanism that prevents producers from overwhelming consumers or downstream dependencies.
- **Consumer scaling:** add consumers/instances within the broker's parallelism constraints. In Kafka, a consumer group cannot actively use more consumers than available partitions for a single topic at one time.

**Interview answer – What happens if a consumer keeps failing on one message?**
I would use bounded retries with delay and avoid retrying a permanent business or validation error forever. After the configured attempts, the message should move to a dead-letter queue with its failure details so it can be investigated and safely replayed after the cause is fixed. I would monitor DLQ depth and age, alert on unusual growth, and ensure replay is idempotent. A poison message should not block unrelated messages indefinitely.

**Interview answer – How do you handle out-of-order events?**
First, I would establish whether ordering is actually a business requirement and define its scope, such as per order or per customer. If required, I would use a stable partition or routing key so related messages are processed in order. I would also include an aggregate version or sequence number and reject, defer or reconcile stale events. Consumers should still tolerate duplicates because ordering does not remove at-least-once delivery.

## 11.6 Distributed locking and concurrency control

A distributed lock coordinates work across multiple application instances. It may be implemented using a database, Redis or a coordination service. It is not a replacement for database constraints or correct transaction design.

**Interview answer – When would you use a distributed lock?**
I would use one only when multiple instances must coordinate a piece of work that cannot safely run concurrently, such as a scheduled job that should have one active owner. The lock needs an expiry or lease, safe ownership verification, and a strategy for process pauses and network failures. For business data, I would first consider optimistic concurrency, unique constraints or database transactions because those are often simpler and safer. A lock alone does not guarantee correctness if a process continues after its lease expires.

## 11.7 Multi-tenancy

A multi-tenant system serves multiple customers or organisations from one application. Common data-isolation approaches are:
- Shared database and shared schema, with a `TenantId` on tenant-owned rows.
- Shared database with a separate schema per tenant.
- Separate database per tenant.

**Interview answer – How would you design multi-tenancy?**
I would choose the isolation model based on security, compliance, scale, cost and operational requirements. In a shared-schema model, tenant identity must be established from a trusted authenticated context, not blindly accepted from a request body. Every data access must enforce tenant filtering, and I would test for cross-tenant data leakage. Separate databases provide stronger isolation but increase provisioning, migration, monitoring and operational complexity.

## 11.8 Service mesh and mTLS

A service mesh provides infrastructure for service-to-service communication, commonly including mutual TLS, traffic policies, retries, telemetry and service identity. It may use sidecar proxies or a sidecar-less data plane.

**Interview answer – Do all microservices need a service mesh?**
No. A service mesh can standardise security and traffic management across a large environment, but it adds operational complexity, resource use and another layer to troubleshoot. For a small system, application-level HTTP clients, platform networking and managed identity may be sufficient. I would introduce a mesh when the organisation has a real need for consistent service identity, mTLS and traffic policies at scale.

## 11.9 Database-per-service: reporting and cross-service queries

Database-per-service means a service owns its data and other services do not directly query its tables. It does not mean the organisation can never create a combined report.

Possible approaches:
- API composition for a small number of real-time queries.
- Local read models updated by integration events.
- A reporting/analytics store populated from events or data pipelines.
- Change data capture (CDC) where appropriate.

**Interview answer – How do you build a report that needs data from several services?**
I would avoid joining the operational databases directly because that couples the services to each other's schemas. For a small real-time screen, an API composition layer may call the owning services. For complex or high-volume reporting, I would create a separate read/reporting model populated through events or a data pipeline. I would accept that this reporting model may be eventually consistent and make its refresh delay visible where it matters.

---

# 12. Interview-Ready Answers: Explain These Clearly

The answers below are deliberately written as complete spoken responses. Understand the reasoning and adapt the wording; do not memorise them mechanically.

## 12.1 What is microservices architecture?
Microservices architecture is an approach where an application is divided into independently deployable services, and each service owns a specific business capability and the data related to that capability. Services communicate through well-defined APIs or asynchronous messages. The main benefits are independent deployment, scaling and team ownership. However, it also introduces network failures, distributed data consistency, observability, deployment and operational complexity. I would choose it when the business and team structure justify that complexity, rather than splitting an application just to make it smaller.

## 12.2 How do you identify a microservice boundary?
I start with business capabilities and domain boundaries rather than technical layers. I look at which business rules and data change together, which team owns the capability, and how frequently it needs to evolve independently. Domain-Driven Design concepts such as bounded contexts help identify boundaries. I also check whether the proposed service can own its data and expose a clear contract. If two services constantly need synchronous calls or direct access to each other's tables, that may indicate a poor boundary.

## 12.3 Why database per service?
Each service should control its own persistence model so it can change its schema and release independently. If another service directly reads or writes its tables, the database schema becomes an implicit shared contract and changes can break consumers. When another service needs the information, it should use an API, consume an event, or maintain a local read model. The trade-off is that cross-service queries and transactions become more difficult, so we need patterns such as API composition, CQRS read models and Sagas.

## 12.4 REST vs gRPC vs messaging?
I use REST when I need a simple HTTP API that is easy for browsers, external clients and general integrations to consume. I consider gRPC for efficient, strongly typed service-to-service communication, especially when streaming or lower payload overhead is useful. I use messaging when the caller does not need an immediate response and the work can happen asynchronously. Messaging helps decouple availability and absorb traffic spikes, but it introduces eventual consistency, duplicate delivery, retries and message-contract management. The choice depends on the interaction, not on one technology being universally better.

## 12.5 RabbitMQ vs Kafka?
RabbitMQ is commonly used as a message broker for routing messages to queues and distributing background work. It provides exchanges, bindings, acknowledgements and queue-based consumption. Kafka is a distributed event log where records are retained for a configured period and consumers track their offsets, so they can replay events. Kafka is particularly useful for high-throughput event streams and multiple independent consumers. RabbitMQ is often a natural fit for task queues and command-style workflows. Both can be used in event-driven systems; I would choose based on ordering, replay, throughput, routing and operational requirements.

## 12.6 What is eventual consistency?
Eventual consistency means that after a change occurs in one service, other services may not see that change immediately. They become consistent after the relevant events have been delivered and processed. For example, an order may be created as Pending, then inventory and payment services process their work, and the order eventually becomes Confirmed. The application must represent intermediate states and handle delays or failures instead of assuming every service is updated in one database transaction.

## 12.7 Explain Saga with an example.
A Saga manages a business transaction that spans multiple services by breaking it into local transactions. In an e-commerce checkout, the order service creates a pending order, inventory reserves stock, and payment attempts to charge the customer. If payment succeeds, the order is confirmed. If payment fails, the system performs compensating actions such as releasing reserved stock and cancelling the order. Each service commits its own local transaction, so the overall workflow is eventually consistent rather than one ACID transaction across all databases. A Saga can be choreography-based, where services react to events, or orchestration-based, where a coordinator manages the steps.

## 12.8 Explain the Outbox pattern.
The Outbox pattern solves the dual-write problem. If a service first saves business data and then publishes an event, the application can crash between those operations and leave the database updated while the event is lost. With the Outbox pattern, the service writes both the business change and an outgoing-message record in the same local database transaction. A background publisher reads pending records and sends them to the broker. Because a publisher can crash after publishing but before marking the record as sent, the same message may be published again. Therefore, consumers must be idempotent, and production implementations need safe concurrent claiming, retry handling and monitoring.

## 12.9 What is idempotency?
An operation is idempotent when repeating it has the same business effect as performing it once. This matters because HTTP clients and message brokers may retry operations, and message delivery is often at least once. For a payment API, the client can send an idempotency key. The payment service stores the key and the outcome so a retry returns the original result instead of charging again. For message consumers, a processed-message identifier can be stored in the same database transaction as the business update. If an external payment provider is involved, the same stable idempotency key should also be passed to that provider when supported.

## 12.10 How do you make microservices resilient?
I assume every network dependency can be slow or unavailable. I use timeouts so requests do not wait indefinitely, bounded retries with exponential backoff and jitter for transient failures, and circuit breakers to stop repeatedly calling an unhealthy dependency. Bulkheads and concurrency limits prevent one dependency from consuming all available resources. I use asynchronous messaging when an immediate response is not required, and I design operations to be idempotent before retrying them. I also monitor failure rates, latency, queue depth and circuit-breaker state so resilience behaviour is visible.

## 12.11 What is the difference between retry and circuit breaker?
Retry attempts an operation again when a failure is believed to be transient. It is useful for short network interruptions, but retries must be bounded and delayed to avoid increasing pressure on an unhealthy service. A circuit breaker stops sending calls after failures cross a configured threshold. It moves from Closed to Open and later Half-Open to test recovery. Retry tries again; circuit breaker temporarily prevents calls. They complement each other, but retry policies must not keep hammering a dependency while its circuit is open.

## 12.12 How do you secure microservices?
I use an identity provider to authenticate users and issue access tokens. The gateway can validate the token, but each service should also validate the issuer, audience, signature, expiry and required scopes or roles rather than trusting the internal network. For downstream calls, I use delegated token propagation or token exchange when acting on behalf of a user, and client credentials or workload identity for service-to-service calls without a user. Communication should use TLS, secrets should be stored in a secret manager, and each service should have only the permissions it needs.

## 12.13 How do you troubleshoot a slow request across services?
I start with the request or trace identifier and inspect the distributed trace to see how much time each service and dependency consumed. I compare latency, error rate, throughput and resource metrics to identify whether the issue is in application code, a database, a broker or an external API. I then inspect structured logs for the affected trace and service. I avoid guessing from a single service's logs because the delay may be caused by a downstream dependency or queue backlog.

## 12.14 How do you deploy microservices independently?
Each service should have its own build, test, image and deployment pipeline. Before deployment, I verify unit, integration and contract tests. I prefer backward-compatible API and message changes so old and new service versions can run together during rollout. For database changes, I use expand-and-contract: add the new schema first, deploy code that supports both shapes, migrate data, and remove the old schema only after consumers have moved. Depending on risk, I use rolling, canary or blue-green deployment with health checks and rollback criteria.

## 12.15 What is the difference between liveness and readiness?
Liveness indicates whether the process is alive and should continue running. If liveness fails, an orchestrator may restart the container. Readiness indicates whether the instance is ready to receive traffic. A service may be alive but not ready because it is still starting or cannot serve requests safely. I avoid making liveness depend on every downstream dependency because a temporary database outage could cause all application instances to restart repeatedly. Readiness checks should reflect whether the instance can serve its intended workload.

---

# 13. Production Troubleshooting Scenarios

For each scenario, answer in this order: clarify impact → identify evidence → contain the issue → restore service → prevent recurrence. Mention logs, metrics and traces rather than jumping straight to a design pattern.

## Scenario 1: RabbitMQ is unavailable. What happens to new orders?
If order creation is designed with a transactional outbox, the order and outgoing event can still be committed in the Order database while the broker is unavailable. The outbox publisher retries later, so the event is not lost. I would monitor the age and count of pending outbox records, alert if the backlog grows, and ensure the publisher uses bounded retries and safe concurrency. The business API should communicate the order's Pending state rather than claiming that every downstream step has completed.

## Scenario 2: A consumer receives the same event twice.
I assume duplicate delivery is possible. The consumer checks a stable message or business-operation identifier and performs the business update and insertion of the processed-message marker in one local transaction. A unique constraint on the identifier protects against concurrent duplicate processing. If the consumer calls an external provider, it also uses a stable idempotency key with that provider where available.

## Scenario 3: The queue backlog is continuously increasing.
I would inspect message arrival rate, successful processing rate, consumer errors, processing duration, unacknowledged messages, DLQ depth and downstream dependency latency. If consumers are healthy but under-provisioned, I would scale them within the broker's parallelism limits. If processing is slow because a database or external API is saturated, adding consumers could make the problem worse, so I would fix the bottleneck or apply backpressure. I would also check for poison messages and uneven partition or routing-key distribution.

## Scenario 4: Payment service is slow and Order API requests are timing out.
I would first inspect traces and dependency metrics to confirm Payment is the bottleneck. I would apply a sensible timeout and circuit breaker to protect Order, and bounded retry only if the operation is safe and the failure is transient. For a checkout workflow, I would usually prefer asynchronous payment processing if the business can accept a Pending order state. I would avoid retrying a charge blindly; use an idempotency key and reconcile uncertain payment outcomes with the payment provider.

## Scenario 5: A database is unavailable after a deployment.
I would confirm whether the issue is connectivity, credentials, capacity, schema compatibility or a migration problem. I would stop or roll back the deployment if the new version is causing failures, while checking whether the database migration is backward-compatible. I would not automatically roll back destructive schema changes. The long-term prevention is expand-and-contract migrations, deployment health checks, tested rollback procedures and alerts for database connection failures and saturation.

## Scenario 6: CPU and memory are high in one service.
I would compare resource metrics with request rate, latency, garbage collection, thread-pool activity, database calls and recent deployments. I would use profiling or traces to identify expensive code paths rather than immediately increasing replicas. If the service is stateless and the bottleneck is compute capacity, scaling out may help. I would also verify container resource requests and limits, memory leaks, unbounded queues and concurrency settings.

## Scenario 7: A message is in the DLQ. Can we replay it?
Not immediately. First inspect the payload, headers, failure reason and consumer version. Determine whether it failed because of a transient dependency, invalid data or a code defect. Fix the root cause, validate the message against the current contract, then replay it through a controlled process. The consumer must be idempotent because the business operation may already have partially completed before the failure.

## Scenario 8: Two services need to update the same business record.
That is often a sign that ownership is unclear. I would identify which service owns the business capability and make that service the authority for the data. The other service should request a change through an API or command/event workflow. I would not allow both services to write the same database tables because that creates hidden coupling and makes consistency difficult to reason about.

## Scenario 9: A new event contract breaks an older consumer.
I would use backward-compatible changes wherever possible: add optional fields, preserve existing field meaning, and avoid renaming or removing fields until consumers have migrated. I would add contract tests and deploy the consumer/provider changes in a safe order. For an unavoidable breaking change, I would introduce a new event version or contract and support both versions during migration.

## Scenario 10: One tenant is consuming most of the system's resources.
I would confirm the tenant-level request rate, queue depth, database usage and expensive operations. I would apply tenant-aware rate limits or quotas, isolate workloads where necessary, and prioritise critical traffic. If the architecture uses shared storage, I would ensure one tenant's workload cannot bypass isolation or exhaust shared capacity. For large tenants, a dedicated database or workload may be justified, but that increases operational cost.

---

# 14. Important Corrections and Implementation Notes

Use these clarifications when explaining the original examples. They prevent technically shallow or misleading answers in interviews.

1. **CAP theorem:** Do not say that a microservices system simply chooses two out of three in every normal situation. CAP describes trade-offs when a network partition occurs: a distributed system must choose whether to reject some operations to preserve strong consistency or continue responding with potentially stale data. Partition tolerance is not a practical option to switch off in a distributed system.
2. **Outbox publishing:** Publishing a message and then marking its outbox row as processed can result in duplicate publication if the process crashes after the broker accepts the message but before the database update commits. Design for at-least-once delivery and idempotent consumers. Multiple publisher instances also need safe row claiming or locking to avoid processing the same rows concurrently.
3. **Inbox transaction:** The business update and the processed-message marker must commit atomically in the consumer's database. Add a unique constraint on the message identifier to protect against concurrent duplicate delivery.
4. **External payment calls:** A local inbox transaction cannot make a remote payment-provider call atomic with your database. Use the provider's idempotency mechanism where available, persist operation state, and reconcile uncertain outcomes rather than assuming a timeout means the charge failed.
5. **Idempotency API sample:** A simple read-then-charge-then-insert sequence is not safe under concurrent requests. Two requests with the same key could both pass the initial lookup. Use a unique constraint and a transaction/claim strategy, and store the request fingerprint and final response. Reject reuse of the same key with a different request body.
6. **Saga compensation:** A compensating action is a new business operation, not a database rollback. A refund may fail or be delayed; model compensation states, retries and manual intervention where required.
7. **CAP and eventual consistency:** Eventual consistency is not automatically the same as choosing availability. Explain the consistency model of the particular data flow and what the user sees while updates are pending.
8. **RabbitMQ and Kafka:** Avoid absolute statements such as RabbitMQ has no replay or Kafka is always faster. Capabilities depend on configuration and design. The core distinction is queue-oriented broker/routing versus retained partitioned event log.
9. **Exactly-once processing:** Be precise about scope. A broker may offer transactional or exactly-once features within a bounded ecosystem, but end-to-end exactly-once business effects across databases and external systems are difficult. Idempotency and deduplication remain important.
10. **Docker Compose readiness:** `depends_on: service_started` only indicates that the container has started; it does not prove the database is ready to accept connections. Use a health check and `condition: service_healthy` where supported, and still implement application-level connection retry/backoff.
11. **JWT forwarding:** Forwarding a user's access token is appropriate only when the downstream API is an intended audience and the token has the required scopes. Otherwise use token exchange/on-behalf-of flow. For background or machine-to-machine work, use workload identity or client credentials rather than forwarding a user's token.
12. **Liveness checks:** Do not make liveness fail merely because a remote database or broker is temporarily unavailable. This can trigger restart loops. Keep liveness focused on the process and use readiness/dependency health to control traffic appropriately.
13. **Service independence:** Separate projects and containers alone do not create good microservices. Independent data ownership, deployability, team ownership and stable contracts matter more.
14. **Retries:** Do not retry every 5xx or every exception blindly. Respect the operation's idempotency, retry budget, timeout budget and server-provided guidance such as `Retry-After` for 429 responses.
15. **Kubernetes scaling:** More replicas do not fix a saturated shared database or a serial bottleneck. Check downstream capacity, resource requests/limits, readiness, graceful shutdown and autoscaling signals.

---

# 15. Interview Preparation Plan (Approximately 30–32 Hours)

This plan is designed for interview readiness, not for mastering every platform feature. If you have only 14 hours, use the priority plan below and postpone the mini project and lower-priority advanced topics.

| Study block | Focus | Time |
|---|---|---:|
| 1 | Fundamentals, monolith vs microservices, DDD, service boundaries | 2 h |
| 2 | REST, gRPC, sync vs async, RabbitMQ and Kafka | 3 h |
| 3 | Database per service, eventual consistency, Saga, Outbox, Inbox, idempotency | 4 h |
| 4 | Resilience, retries, circuit breaker, timeouts, rate limiting | 2 h |
| 5 | API Gateway, service discovery, auth, JWT, OAuth2/OIDC | 2 h |
| 6 | Observability, logs, metrics, tracing, health checks | 2 h |
| 7 | Docker, Compose, Kubernetes essentials | 3 h |
| 8 | Testing, contract testing, versioning, CI/CD and deployment | 2 h |
| 9 | Senior topics: caching, DDD aggregates, Strangler Fig, message ordering, DLQ | 3 h |
| 10 | E-commerce design and mini-project walkthrough | 4 h |
| 11 | Scenario practice, mock interviews and revision | 3–5 h |
| | **Total** | **30–32 h** |

## If you have only 14 hours

Prioritise the topics most likely to be discussed in a .NET backend microservices interview:

1. Fundamentals, service boundaries and DDD – 1 hour.
2. REST vs gRPC vs messaging; RabbitMQ vs Kafka – 2 hours.
3. Database per service, eventual consistency, Saga, Outbox and idempotency – 4 hours.
4. Resilience: timeout, retry, circuit breaker and cascading failures – 1.5 hours.
5. API Gateway and service-to-service authentication – 1.5 hours.
6. Observability and production troubleshooting – 1 hour.
7. Docker and Kubernetes essentials – 1 hour.
8. E-commerce design plus scenario/mock questions – 2 hours.

Do not try to read every line with equal attention. Be strongest in distributed data, messaging, failure handling and the end-to-end design scenario.

---

# 16. How to Answer Microservices Questions in an Interview

Use this structure for conceptual and scenario questions:

1. **Define it:** explain the concept in one or two complete sentences.
2. **Explain the problem:** what goes wrong without it?
3. **Give an example:** use an Order, Payment or Inventory workflow.
4. **Explain the .NET implementation:** mention relevant libraries or framework features only when you understand them.
5. **Discuss trade-offs:** explain the downside, failure mode or alternative.

Example question: "Why would you use the Outbox pattern?"

A strong answer is not just "to avoid message loss". Explain the dual-write failure, say that the business row and outbox row are committed in one local transaction, describe the background publisher, acknowledge duplicate publication, and explain why the consumer must be idempotent. That shows understanding of both the pattern and its limitations.

## Final readiness checklist

You are ready to discuss a topic when you can do all of the following without reading the notes:
- [ ] Explain it in 60–90 seconds using complete sentences.
- [ ] Give a realistic Order/Payment/Inventory example.
- [ ] Explain what happens when a dependency fails.
- [ ] Describe how you would implement it in a .NET application.
- [ ] Compare it with at least one alternative and explain the trade-off.
- [ ] Answer two follow-up questions without relying on memorised one-liners.
- [ ] Draw the flow or architecture on a whiteboard.

**Most important interview advice:** Do not claim production experience with tools or patterns you have only studied. You can confidently say, "I have implemented a small demonstration of this" or "I understand the design and would approach it this way." Interviewers value clear reasoning, honest experience and an understanding of failure cases.

