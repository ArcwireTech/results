namespace Arcwire.Results;

/// <summary>The input is wrong, whatever the current state is.</summary>
/// <param name="Message">A summary, written for the caller. Say what is wrong in the details.</param>
public sealed record Invalid(string Message = "The request isn't valid.") : Error(Message)
{
    /// <summary>Everything that is wrong with the input. It can be empty.</summary>
    public IReadOnlyList<ErrorDetail> Details { get; private init; } = ErrorDetailList.Empty;

    /// <summary>Returns a copy of this error with another detail, which doesn't apply to a field.</summary>
    public Invalid WithDetail(string message, IErrorCode<Invalid>? code = null) => WithDetail(null, message, code);

    /// <summary>Returns a copy of this error with another detail.</summary>
    /// <param name="field">The field it applies to, if it applies to one.</param>
    /// <param name="message">What went wrong, written for the caller.</param>
    /// <param name="code">A code that callers can match on, if there is one.</param>
    public Invalid WithDetail(string? field, string message, IErrorCode<Invalid>? code = null) =>
        this with { Details = ErrorDetailList.Append(Details, new ErrorDetail(field, message, code)) };
}
