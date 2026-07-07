namespace Receipt;

/// <summary>
/// Result of executing a command handler, returned by the host-provided
/// execute delegate. A null <see cref="Outcome" /> signals that the handler
/// returned an error and the receipt should not be stored.
/// </summary>
public sealed record HandlerExecution(CommandOutcome? Outcome, CapturedResource? Resource);
