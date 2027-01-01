namespace Arcwire.Results;

/// <summary>The input is wrong, whatever the current state is.</summary>
/// <exception cref="ArgumentException">There are no details.</exception>
public sealed record Invalid(params IReadOnlyList<ErrorDetail> Details) : Error(Join(Details))
{
    /// <summary>Everything that is wrong with the input. There is always at least one.</summary>
    public IReadOnlyList<ErrorDetail> Details { get; } = new ErrorDetailList(Details);

    /// <summary>Adds another detail.</summary>
    public Invalid And(ErrorDetail detail) => new([.. Details, detail]);

    /// <summary>Adds a code that fits this error. With several details, it goes on the last one.</summary>
    public Invalid WithErrorCode(IErrorCode<Invalid> code) => new([.. Details.SkipLast(1), Details[^1] with { Code = code }]);
}
