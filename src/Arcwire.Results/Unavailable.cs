namespace Arcwire.Results;

/// <summary>Something this depends on failed or can't be reached, including when a circuit breaker is open.</summary>
/// <param name="Message">What isn't available, written for the caller.</param>
/// <param name="RetryAfter">How long to wait before trying again, if that is known.</param>
public sealed record Unavailable(string Message, TimeSpan? RetryAfter = null) : Error(Message)
{
    /// <summary>A code that callers can match on, if there is one.</summary>
    public IErrorCode<Unavailable>? Code { get; private init; }

    /// <summary>Returns a copy of this error with a code.</summary>
    public Unavailable WithCode(IErrorCode<Unavailable> code) => this with { Code = code };
}
