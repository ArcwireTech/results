namespace Arcwire.Results;

/// <summary>One of the things that went wrong. Add them with <c>WithDetail</c> on the error.</summary>
public sealed record ErrorDetail
{
    internal ErrorDetail(string? field, string message, string? code) => (Field, Message, Code) = (field, message, code);

    /// <summary>The field it applies to, if it applies to one.</summary>
    public string? Field { get; }

    /// <summary>What went wrong, written for the caller.</summary>
    public string Message { get; }

    /// <summary>A code for what went wrong, if there is one.</summary>
    public string? Code { get; }
}
