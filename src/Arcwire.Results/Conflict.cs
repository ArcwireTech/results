namespace Arcwire.Results;

/// <summary>The input is fine, but the current state doesn't allow it.</summary>
/// <param name="Message">What can't be done, written for the caller.</param>
public sealed record Conflict(string Message) : Error(Message)
{
    /// <summary>Every reason it isn't allowed. It can be empty.</summary>
    public IReadOnlyList<ErrorDetail> Details { get; private init; } = ErrorDetailList.Empty;

    /// <summary>Returns a copy of this error with another detail, which doesn't apply to a field.</summary>
    public Conflict WithDetail(string message, IErrorCode<Conflict>? code = null) => WithDetail(null, message, code);

    /// <summary>Returns a copy of this error with another detail.</summary>
    /// <param name="field">The field it applies to, if it applies to one.</param>
    /// <param name="message">What went wrong, written for the caller.</param>
    /// <param name="code">A code that callers can match on, if there is one.</param>
    public Conflict WithDetail(string? field, string message, IErrorCode<Conflict>? code = null) =>
        this with { Details = ErrorDetailList.Append(Details, new ErrorDetail(field, message, code)) };
}
