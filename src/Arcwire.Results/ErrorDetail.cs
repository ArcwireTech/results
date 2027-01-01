namespace Arcwire.Results;

/// <summary>One thing that went wrong.</summary>
/// <param name="Field">The field it applies to, if it applies to one.</param>
/// <param name="Message">What went wrong, written for the caller.</param>
public sealed record ErrorDetail(string? Field, string Message)
{
    /// <summary>Creates a detail that doesn't apply to a field.</summary>
    public ErrorDetail(string message) : this(null, message) { }

    /// <summary>
    /// A code that callers can match on, if there is one. It is set with <c>WithErrorCode</c> on the error,
    /// because the error decides which codes fit.
    /// </summary>
    public IErrorCode? Code { get; internal init; }

    /// <summary>Lets a plain message be used wherever a detail is expected.</summary>
    public static implicit operator ErrorDetail(string message) => new(message);
}
