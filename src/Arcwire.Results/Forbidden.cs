namespace Arcwire.Results;

/// <summary>The caller isn't allowed to do this.</summary>
/// <param name="Message">What isn't allowed, written for the caller.</param>
public sealed record Forbidden(string Message) : Error(Message)
{
    /// <summary>A code that callers can match on, if there is one.</summary>
    public IErrorCode<Forbidden>? Code { get; private init; }

    /// <summary>Returns a copy of this error with a code.</summary>
    public Forbidden WithCode(IErrorCode<Forbidden> code) => this with { Code = code };
}
