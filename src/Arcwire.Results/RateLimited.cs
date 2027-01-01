using Microsoft.Extensions.Logging;

namespace Arcwire.Results;

/// <summary>The caller has done this too often, or has used up an allowance.</summary>
/// <param name="Message">Which limit was reached, written for the caller.</param>
/// <param name="RetryAfter">How long to wait before trying again, if that is known.</param>
public record RateLimited(string Message, TimeSpan? RetryAfter = null) : Error(Message)
{
    /// <inheritdoc/>
    public override int EventId => 429;

    /// <inheritdoc/>
    public override LogLevel Severity => LogLevel.Warning;
}
