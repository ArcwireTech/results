namespace Arcwire.Results;

/// <summary>The thing that was asked for doesn't exist.</summary>
/// <param name="Message">What doesn't exist, written for the caller.</param>
public record NotFound(string Message) : Error(Message)
{
    /// <inheritdoc/>
    public override int EventId => 404;
}
