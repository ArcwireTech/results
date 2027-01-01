namespace Arcwire.Results;

/// <summary>The input is wrong, whatever the current state is.</summary>
/// <exception cref="ArgumentException">There are no details.</exception>
public sealed record Invalid(params IReadOnlyList<ErrorDetail> Details) : Error(Join(Details))
{
    /// <summary>Everything that is wrong with the input. There is always at least one.</summary>
    public IReadOnlyList<ErrorDetail> Details { get; } = new ErrorDetailList(Details);
}
