namespace Arcwire.Results;

/// <summary>One thing that went wrong.</summary>
/// <param name="Field">The field it applies to, if it applies to one.</param>
/// <param name="Message">What went wrong, written for the caller.</param>
/// <param name="Code">A code that callers can match on, if there is one.</param>
public sealed record ErrorDetail(string? Field, string Message, ErrorCode? Code = null)
{
    /// <summary>Creates a detail that doesn't apply to a field.</summary>
    public ErrorDetail(string message) : this(null, message) { }

    /// <summary>Creates a detail with a code that doesn't apply to a field.</summary>
    public ErrorDetail(string message, ErrorCode code) : this(null, message, code) { }

    /// <summary>Lets a plain message be used wherever a detail is expected.</summary>
    public static implicit operator ErrorDetail(string message) => new(message);
}
