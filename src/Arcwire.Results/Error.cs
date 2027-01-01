namespace Arcwire.Results;

/// <summary>
/// An expected failure. The set is closed, so a switch that handles every error in this library is exhaustive.
/// </summary>
/// <param name="Message">What went wrong, whichever error it is. An error with several details joins their messages.</param>
public closed record Error(string Message)
{
    private protected static string Join(IReadOnlyList<ErrorDetail> details) =>
        string.Join(" ", new ErrorDetailList(details).Select(detail => detail.Message));
}
