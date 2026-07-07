namespace Receipt;

/// <summary>
/// Per-endpoint configuration for idempotent command receipts. Built by
/// <see cref="ReceiptOptionsBuilder{TRequest}" /> via the
/// <c>WithReceipt&lt;TRequest&gt;</c> fluent extension.
/// </summary>
/// <remarks>
/// <para>
/// <b>Type erasure:</b> <see cref="ScopeResolver" /> and
/// <see cref="FingerprintProjection" /> are typed as <c>Func&lt;object?, ...&gt;</c>
/// rather than <c>Func&lt;TRequest, ...&gt;</c>. This is deliberate — it keeps
/// Receipt core HTTP-free and transport-agnostic. The
/// <c>ReceiptEndpointFilter&lt;TRequest&gt;</c> in Receipt.AspNetCore casts back to
/// <c>TRequest</c> at runtime, and the <c>ScopedBy(Func&lt;HttpContext, string&gt;)</c>
/// / <c>Fingerprint(Func&lt;TRequest, object?&gt;)</c> builder overloads provide
/// compile-time type safety for callers.
/// </para>
/// <para>
/// The properly generic, strongly-typed alternative is
/// <c>CommandContract&lt;TRequest, TResponse&gt;</c> — deferred to v1.1.
/// </para>
/// </remarks>
public sealed record ReceiptOptions
{
    /// <summary>
    /// Human-readable operation name for log/metric correlation. Required.
    /// </summary>
    public string? OperationName { get; init; }

    /// <summary>
    /// Resolves a scope partition key (e.g. tenant, user) from the request
    /// context. Receives <c>HttpContext</c> at runtime, cast to
    /// <c>object?</c> to keep Receipt core HTTP-free.
    /// </summary>
    public Func<object?, string?>? ScopeResolver { get; init; }

    /// <summary>
    /// Override for the idempotency-key header name. Defaults to
    /// <c>Idempotency-Key</c> when null.
    /// </summary>
    public string? KeyHeaderName { get; init; }

    /// <summary>
    /// Projects the request body into a fingerprint payload. Receives
    /// <c>TRequest</c> at runtime, cast to <c>object?</c> to keep Receipt core
    /// HTTP-free.
    /// </summary>
    public Func<object?, object?>? FingerprintProjection { get; init; }

    /// <summary>
    /// When <c>true</c>, the canonical-JSON of the full request body is
    /// included in the fingerprint hash regardless of
    /// <see cref="FingerprintProjection" />.
    /// </summary>
    public bool FingerprintBody { get; init; }

    /// <summary>
    /// When set, the filter snapshots the first EF entity of this type added
    /// by the handler and records its primary key as the created resource.
    /// </summary>
    public Type? CreatedResourceType { get; init; }

    /// <summary>
    /// The <c>DbContext</c> type whose transaction the filter joins. Required
    /// for the one-transaction model.
    /// </summary>
    public Type? DbContextType { get; init; }

    /// <summary>
    /// How long a completed receipt remains valid for replay. Required —
    /// there is no global default.
    /// </summary>
    public TimeSpan? ExpiresAfter { get; init; }
}
