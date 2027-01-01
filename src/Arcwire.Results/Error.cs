namespace Arcwire.Results;

/// <summary>
/// An expected failure. The set is closed, so a switch that handles every error in this library is exhaustive.
/// </summary>
/// <param name="Message">What went wrong, written for the caller.</param>
public closed record Error(string Message)
{
    /// <summary>
    /// Whether the error, or any of its details, has this code. Codes are compared by <see cref="IErrorCode.Value"/>.
    /// </summary>
    public bool HasCode(IErrorCode code)
    {
        IEnumerable<IErrorCode?> codes = this switch
        {
            Invalid error => error.Details.Select(detail => detail.Code),
            Conflict error => error.Details.Select(detail => detail.Code),
            NotFound error => [error.Code],
            Forbidden error => [error.Code],
            Failure error => [error.Code],
            RateLimited error => [error.Code],
            Unavailable error => [error.Code],
        };

        return codes.Any(other => other?.Value == code.Value);
    }
}
