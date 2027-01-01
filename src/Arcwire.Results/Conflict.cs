namespace Arcwire.Results;

/// <summary>The input is fine, but the current state doesn't allow it.</summary>
/// <exception cref="ArgumentException">There are no details.</exception>
public sealed record Conflict(params IReadOnlyList<ErrorDetail> Details) : Error(Join(Details))
{
    /// <summary>Every reason it isn't allowed. There is always at least one.</summary>
    public IReadOnlyList<ErrorDetail> Details { get; } = new ErrorDetailList(Details);
}
