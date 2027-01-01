using Microsoft.Extensions.Logging;

namespace Arcwire.Results;

/// <summary>An expected failure that none of the other errors describe.</summary>
/// <param name="Message">What went wrong, written for the caller.</param>
public record Failure(string Message) : Error(Message)
{
    /// <inheritdoc/>
    public override int EventId => 422;

    /// <inheritdoc/>
    public override LogLevel Severity => LogLevel.Warning;
}
