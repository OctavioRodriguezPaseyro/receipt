# Receipt

Every important command gets a durable receipt. Idempotency, audit, and consequence
tracking come for free.

Receipt is not an idempotency library. It is a command receipt library where
idempotency is a consequence of having receipts. When a command runs, Receipt
records what was requested, what fingerprint it had, what resource it created, and
whether it completed. That record commits in the same transaction as your domain
writes — not in a side-cache that can drift, expire, or survive a rollback. Duplicate
commands are detected by the receipt's existence, not by a cache lookup.

## Why not just use a cache?

Every idempotency library you've seen treats the dedup record as infrastructure
cache: Redis, in-memory, a row with a TTL. That cache is ephemeral, opaque, and
separate from your transaction. When Redis restarts, your guarantees reset. When
the cache says "done" but your DB transaction rolled back, the caller gets a replay
of a response for a command that never committed.

A receipt is a domain record. It lives in your database, commits with your writes,
and is queryable:

```csharp
var today = DateTimeOffset.UtcNow.Date;

var receipts = await db.Set<ReceiptRecordEntity>()
    .Where(r => r.ScopeKey == tenantId && r.CreatedAt >= today)
    .Select(r => new
    {
        r.OperationName,
        r.Status,
        r.PrimaryResourceType,
        r.PrimaryResourceId,
        r.CreatedAt,
    })
    .ToListAsync();
```

That's a LINQ query against your own `DbContext`, not a Redis scan.

## Quick start

```csharp
app.MapPost("/cases", CreateCase)
   .WithReceipt<CreateCaseRequest>(x => x
       .Operation("CreateCase")
       .KeyFromHeader("Idempotency-Key")
       .ScopedBy(ctx => ctx.GetTenantId())
       .Fingerprint(req => new { req.Title, req.Description })
       .ReplayCreatedResource<Case>()
       .UseSameTransactionAs<AppDbContext>()
       .ExpiresAfter(TimeSpan.FromHours(24)));
```

First request runs the handler, creates the case, and writes the receipt — all in
one transaction. A duplicate with the same key and matching fingerprint replays the
original response without re-executing. A duplicate with a different body is
rejected with `409 receipt.fingerprint_mismatch`.

## What you get

- **Idempotency.** Same key + same command = replay, not re-execute.
- **Audit.** Every receipt records who, what, when, and what it produced.
- **Consequence tracking.** Created resources are recorded as typed consequences
  with their primary key, so you know exactly what each command did.
- **Transactional consistency.** Receipt and domain write commit together or not
  at all. No phantom receipts after a rollback.
- **Observability.** Structured log events and .NET Meter counters for every
  lifecycle stage.

## What it isn't

- **Not rate limiting.** A stampeding user sending different payloads gets different
  receipts. Use `System.Threading.RateLimiting` for throttling.
- **Not method-level audit.** Receipts are command-level: "refund command for order
  123 produced a $50 refund." Not "user X called method Y at 14:32." Use Serilog
  or OpenTelemetry for access logging.
- **Not a message broker.** Receipt does not own your transport, pipeline, or
  pub/sub. It sits alongside whatever you already use — HTTP today, message
  consumers next.

## Fluent API

| Method                                | Purpose                                              |
|---------------------------------------|------------------------------------------------------|
| `.Operation(name)`                    | Logical operation name for the receipt               |
| `.KeyFromHeader(header)`              | Header to extract the idempotency key                |
| `.ScopedBy(resolver)`                 | Scope resolver (e.g. tenant ID, user ID)             |
| `.Fingerprint(projection)`            | Canonical JSON projection for request fingerprinting |
| `.FingerprintBody()`                  | Fingerprint the entire request body                  |
| `.ReplayCreatedResource<T>()`         | Track the primary EF Core entity created             |
| `.UseSameTransactionAs<TDbContext>()` | Share the EF transaction (mandatory)                 |
| `.ExpiresAfter(duration)`             | Receipt expiry duration                              |

## Error codes

| Status | Code                            | Description                                 |
|--------|---------------------------------|---------------------------------------------|
| 400    | `receipt.key_required`          | Idempotency key header is missing           |
| 409    | `receipt.fingerprint_mismatch`  | Same key used with a different request body |
| 409    | `receipt.operation_in_progress` | Concurrent request is still being processed |

## Demo

`examples/CasesApi` is a working minimal API with SQLite (`receipts.db`)
demonstrating `POST /cases` with a full receipt flow. Run it:

```sh
dotnet run --project examples/CasesApi
```

```http
POST /cases
Idempotency-Key: abc123
Content-Type: application/json

{ "title": "Tree dispute", "description": "Neighbor's tree overhangs" }
```

Retry the same request and observe the same `201 Created` and response body.

## Packages

- `Receipt` — domain model, ports, options, meter (minimal abstractions only)
- `Receipt.AspNetCore` — endpoint filter, `WithReceipt<TRequest>`, ProblemDetails
- `Receipt.EntityFrameworkCore` — EF Core persistence adapter, cleanup worker

## Requirements

- .NET 10
- ASP.NET Core Minimal APIs
- EF Core with a relational provider (SQLite for dev/test, Postgres for production)

## Roadmap

**Today:** ASP.NET Core Minimal API endpoints with EF Core.

**Next:** Message consumers. Same receipts, same store, same audit — whether the
command arrives via HTTP or via your message broker. Receipt won't own the
pipeline; it will sit alongside MassTransit, NServiceBus, Azure Service Bus, or raw
`IHostedService` consumers and provide the same durable record layer.
