namespace Arcwire.Results;

/// <summary>The caller isn't allowed to do this.</summary>
/// <param name="Message">What isn't allowed, written for the caller.</param>
public record Forbidden(string Message) : Error(Message)
{
    /// <inheritdoc/>
    public override int EventId => 403;
}
