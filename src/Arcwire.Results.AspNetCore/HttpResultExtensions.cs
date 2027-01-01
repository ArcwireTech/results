namespace Arcwire.Results.AspNetCore;

/// <summary>Turns results into HTTP responses.</summary>
public static class HttpResultExtensions
{
    /// <summary>
    /// Returns 200 with the value, or a problem details response for the error. Choose a different success
    /// response with the methods on <see cref="HttpResult{T}"/>, such as <c>.Created(…)</c>.
    /// </summary>
    public static HttpResult<T> ToHttpResult<T>(this Result<T> result) where T : notnull => new(result);

    /// <summary>
    /// Returns 200 with no body, or a problem details response for the error. Choose a different success response with the
    /// methods on <see cref="HttpResult"/>, such as <c>.Accepted()</c>.
    /// </summary>
    public static HttpResult ToHttpResult(this Result result) => new(result);

    /// <summary>Converts an error to a problem details response.</summary>
    public static ErrorHttpResult ToProblem(this Error error) => new(error);
}
