namespace Arcwire.Results;

/// <summary>Something this depends on failed or can't be reached, including when a circuit breaker is open.</summary>
/// <param name="Message">What isn't available, written for the caller.</param>
/// <param name="RetryAfter">How long to wait before trying again, if that is known.</param>
public record Unavailable(string Message, TimeSpan? RetryAfter = null) : Error(Message);
