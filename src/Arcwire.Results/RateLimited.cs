namespace Arcwire.Results;

/// <summary>The caller has done this too often, or has used up an allowance.</summary>
/// <param name="Detail">Which limit was reached.</param>
/// <param name="RetryAfter">How long to wait before trying again, if that is known.</param>
public sealed record RateLimited(ErrorDetail Detail, TimeSpan? RetryAfter = null) : Error(Detail.Message);
