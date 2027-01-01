using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Arcwire.Results.AspNetCore;

/// <summary>Turns results into HTTP responses.</summary>
public static class HttpResultExtensions
{
    /// <summary>Returns 200 with the value, or a problem details response for the error.</summary>
    public static Results<Ok<T>, ErrorHttpResult> ToHttpResult<T>(this Result<T> result) where T : notnull =>
        result.TryGet(out var value, out var error) ? TypedResults.Ok(value) : error.ToProblem();

    /// <summary>Returns 204, or a problem details response for the error.</summary>
    public static Results<NoContent, ErrorHttpResult> ToHttpResult(this Result<Success> result) =>
        result.TryGet(out _, out var error) ? TypedResults.NoContent() : error.ToProblem();

    /// <summary>Converts an error to a problem details response.</summary>
    public static ErrorHttpResult ToProblem(this Error error) => new(error);
}
