namespace Arcwire.Results;

/// <summary>The caller isn't allowed to do this.</summary>
public sealed record Forbidden(ErrorDetail Detail) : Error(Detail.Message)
{
    /// <summary>Adds a code that fits this error.</summary>
    public Forbidden WithErrorCode(IErrorCode<Forbidden> code) => this with { Detail = Detail with { Code = code } };
}
