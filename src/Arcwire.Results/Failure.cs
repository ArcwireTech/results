namespace Arcwire.Results;

/// <summary>An expected failure that none of the other errors describe.</summary>
public sealed record Failure(ErrorDetail Detail) : Error(Detail.Message)
{
    /// <summary>Adds a code that fits this error.</summary>
    public Failure WithErrorCode(IErrorCode<Failure> code) => this with { Detail = Detail with { Code = code } };
}
