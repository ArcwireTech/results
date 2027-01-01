namespace Arcwire.Results;

/// <summary>
/// An expected failure. The set is closed, so a switch that handles every error in this library is exhaustive.
/// </summary>
/// <param name="Message">What went wrong, whichever error it is. An error with several details joins their messages.</param>
public closed record Error(string Message)
{
    /// <summary>Whether any of the details has this code. Codes are compared by <see cref="IErrorCode.Value"/>.</summary>
    public bool HasErrorCode(IErrorCode code)
    {
        IReadOnlyList<ErrorDetail> details = this switch
        {
            Invalid error => error.Details,
            Conflict error => error.Details,
            NotFound error => [error.Detail],
            Forbidden error => [error.Detail],
            Failure error => [error.Detail],
            RateLimited error => [error.Detail],
            Unavailable error => [error.Detail],
        };

        return details.Any(detail => detail.Code?.Value == code.Value);
    }

    private protected static string Join(IReadOnlyList<ErrorDetail> details) =>
        string.Join(" ", new ErrorDetailList(details).Select(detail => detail.Message));
}
