namespace Arcwire.Results;

/// <summary>The caller has done this too often, or has used up an allowance.</summary>
/// <param name="Message">Which limit was reached, written for the caller.</param>
/// <param name="RetryAfter">How long to wait before trying again, if that is known.</param>
public sealed record RateLimited(string Message, TimeSpan? RetryAfter = null) : Error(Message)
{
    /// <summary>A code that callers can match on, if there is one.</summary>
    public IErrorCode<RateLimited>? Code { get; private init; }

    /// <summary>Returns a copy of this error with a code.</summary>
    public RateLimited WithCode(IErrorCode<RateLimited> code) => this with { Code = code };
}
