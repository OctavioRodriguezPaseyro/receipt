# Receipt

Durable command receipts for ASP.NET Core.

Receipt makes selected command endpoints safely replayable. A command declares how it is scoped, keyed, fingerprinted,
transacted, and what created resource it produces. Receipt stores a durable receipt of the original outcome and replays
that receipt for duplicate submissions.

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

First request creates the case and stores a receipt. Duplicate requests with the same key and matching fingerprint
replay the original `201 Created` response — no duplicate row.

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

## MVP success criteria

1. Two identical concurrent POSTs with the same key execute the handler once.
2. Both callers receive the same successful response.
3. Same key with different body is rejected (`409 receipt.fingerprint_mismatch`).
4. Domain write and completed receipt commit together (same transaction).
5. Created resource is recorded as a receipt consequence.
6. Duplicate replay does not repeat declared consequences.
7. Failed unknown server errors are not replayed by default.
8. Expired receipts are cleaned up.
9. Logs show reserve/replay/complete/fingerprint-mismatch events.
10. The API is explainable in one README screen.

## Demo

`examples/CasesApi` is a working minimal API with SQLite (`receipts.db`) demonstrating `POST /cases` with a full
receipt flow. Run it:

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

- `Receipt` — domain model, ports, options (zero dependencies)
- `Receipt.AspNetCore` — endpoint filter, `WithReceipt<TRequest>`, ProblemDetails
- `Receipt.EntityFrameworkCore` — EF Core persistence adapter, cleanup worker

## Requirements

- .NET 10
- ASP.NET Core Minimal APIs
- EF Core with a relational provider (SQLite for dev/test, Postgres recommended for production)
