namespace Arcwire.Results;

/// <summary>
/// An expected failure. The set is closed, so a switch that handles every error below is exhaustive.
/// </summary>
/// <param name="Message">What went wrong, whichever error it is. An error with several details joins their messages.</param>
public closed record Error(string Message)
{
    private protected static string Join(IReadOnlyList<ErrorDetail> details) => details.Count > 0
        ? string.Join(" ", details.Select(detail => detail.Message))
        : throw new ArgumentException("An error needs at least one detail.", nameof(details));
}

/// <summary>The thing that was asked for doesn't exist.</summary>
public sealed record NotFound(ErrorDetail Detail) : Error(Detail.Message);

/// <summary>The caller isn't allowed to do this.</summary>
public sealed record Forbidden(ErrorDetail Detail) : Error(Detail.Message);

/// <summary>An expected failure that none of the other errors describe.</summary>
public sealed record Failure(ErrorDetail Detail) : Error(Detail.Message);

/// <summary>The input is wrong, whatever the current state is.</summary>
/// <exception cref="ArgumentException">There are no details.</exception>
public sealed record Invalid(params IReadOnlyList<ErrorDetail> Details) : Error(Join(Details))
{
    /// <summary>Everything that is wrong with the input. There is always at least one.</summary>
    public IReadOnlyList<ErrorDetail> Details { get; } = Details;
}

/// <summary>The input is fine, but the current state doesn't allow it.</summary>
/// <exception cref="ArgumentException">There are no details.</exception>
public sealed record Conflict(params IReadOnlyList<ErrorDetail> Details) : Error(Join(Details))
{
    /// <summary>Every reason it isn't allowed. There is always at least one.</summary>
    public IReadOnlyList<ErrorDetail> Details { get; } = Details;
}
