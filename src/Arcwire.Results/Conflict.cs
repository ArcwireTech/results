namespace Arcwire.Results;

/// <summary>The input is fine, but the current state doesn't allow it.</summary>
/// <exception cref="ArgumentException">There are no details.</exception>
public sealed record Conflict(params IReadOnlyList<ErrorDetail> Details) : Error(Join(Details))
{
    /// <summary>Every reason it isn't allowed. There is always at least one.</summary>
    public IReadOnlyList<ErrorDetail> Details { get; } = new ErrorDetailList(Details);

    /// <summary>Adds another detail.</summary>
    public Conflict And(ErrorDetail detail) => new([.. Details, detail]);

    /// <summary>Adds a code that fits this error. With several details, it goes on the last one.</summary>
    public Conflict WithErrorCode(IErrorCode<Conflict> code) => new([.. Details.SkipLast(1), Details[^1] with { Code = code }]);
}
