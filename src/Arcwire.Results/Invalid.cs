namespace Arcwire.Results;

/// <summary>The input is wrong, whatever the current state is.</summary>
/// <param name="Message">A summary, written for the caller. Say what is wrong in the details.</param>
public record Invalid(string Message = "The request isn't valid.") : Error(Message)
{
    /// <inheritdoc/>
    public override int EventId => 400;

    /// <summary>Everything that is wrong with the input. It can be empty.</summary>
    public IReadOnlyList<ErrorDetail> Details { get; private init; } = new ErrorDetailList();

    /// <summary>Returns a copy of this error with another detail, which doesn't apply to a field.</summary>
    public Invalid WithDetail(string message) => WithDetail(null, message);

    /// <summary>Returns a copy of this error with another detail.</summary>
    /// <param name="field">The field it applies to, if it applies to one.</param>
    /// <param name="message">What went wrong, written for the caller.</param>
    /// <param name="code">A code for what went wrong, if there is one.</param>
    public Invalid WithDetail(string? field, string message, string? code = null) =>
        this with { Details = new ErrorDetailList([.. Details, new ErrorDetail(field, message, code)]) };
}
