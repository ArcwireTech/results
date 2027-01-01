namespace Arcwire.Results;

/// <summary>The input is fine, but the current state doesn't allow it.</summary>
/// <param name="Message">What can't be done, written for the caller.</param>
public record Conflict(string Message) : Error(Message)
{
    /// <inheritdoc/>
    public override int EventId => 409;

    /// <summary>Every reason it isn't allowed. It can be empty.</summary>
    public IReadOnlyList<ErrorDetail> Details { get; private init; } = new ErrorDetailList();

    /// <summary>Returns a copy of this error with another detail, which doesn't apply to a field.</summary>
    public Conflict WithDetail(string message) => WithDetail(null, message);

    /// <summary>Returns a copy of this error with another detail.</summary>
    /// <param name="field">The field it applies to, if it applies to one.</param>
    /// <param name="message">What went wrong, written for the caller.</param>
    /// <param name="code">A code for what went wrong, if there is one.</param>
    public Conflict WithDetail(string? field, string message, string? code = null) =>
        this with { Details = new ErrorDetailList([.. Details, new ErrorDetail(field, message, code)]) };
}
