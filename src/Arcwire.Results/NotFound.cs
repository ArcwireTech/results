namespace Arcwire.Results;

/// <summary>The thing that was asked for doesn't exist.</summary>
/// <param name="Message">What doesn't exist, written for the caller.</param>
public sealed record NotFound(string Message) : Error(Message)
{
    /// <summary>A code that callers can match on, if there is one.</summary>
    public IErrorCode<NotFound>? Code { get; private init; }

    /// <summary>Returns a copy of this error with a code.</summary>
    public NotFound WithCode(IErrorCode<NotFound> code) => this with { Code = code };
}
