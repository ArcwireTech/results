namespace Arcwire.Results;

/// <summary>An expected failure that none of the other errors describe.</summary>
/// <param name="Message">What went wrong, written for the caller.</param>
public sealed record Failure(string Message) : Error(Message)
{
    /// <summary>A code that callers can match on, if there is one.</summary>
    public IErrorCode<Failure>? Code { get; private init; }

    /// <summary>Returns a copy of this error with a code.</summary>
    public Failure WithCode(IErrorCode<Failure> code) => this with { Code = code };
}
