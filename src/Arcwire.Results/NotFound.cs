namespace Arcwire.Results;

/// <summary>The thing that was asked for doesn't exist.</summary>
public sealed record NotFound(ErrorDetail Detail) : Error(Detail.Message)
{
    /// <summary>Adds a code that fits this error.</summary>
    public NotFound WithErrorCode(IErrorCode<NotFound> code) => this with { Detail = Detail with { Code = code } };
}
