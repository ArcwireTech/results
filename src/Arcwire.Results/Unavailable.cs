namespace Arcwire.Results;

/// <summary>Something this depends on failed or can't be reached, including when a circuit breaker is open.</summary>
/// <param name="Detail">What isn't available.</param>
/// <param name="RetryAfter">How long to wait before trying again, if that is known.</param>
public sealed record Unavailable(ErrorDetail Detail, TimeSpan? RetryAfter = null) : Error(Detail.Message)
{
    /// <summary>Adds a code that fits this error.</summary>
    public Unavailable WithErrorCode(IErrorCode<Unavailable> code) => this with { Detail = Detail with { Code = code } };
}
