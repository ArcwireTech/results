using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Arcwire.Results.AspNetCore;

/// <summary>Turns results into minimal API responses.</summary>
public static class HttpResultExtensions
{
    /// <summary>Returns 200 with the value, or a problem details response for the error.</summary>
    public static Results<Ok<T>, ProblemHttpResult> ToHttpResult<T>(this Result<T> result) where T : notnull =>
        result.TryGet(out var value, out var error) ? TypedResults.Ok(value) : error.ToProblem();

    /// <summary>Returns 204, or a problem details response for the error.</summary>
    public static Results<NoContent, ProblemHttpResult> ToHttpResult(this Result<Success> result) =>
        result.TryGet(out _, out var error) ? TypedResults.NoContent() : error.ToProblem();

    /// <summary>Converts an error to a problem details response.</summary>
    public static ProblemHttpResult ToProblem(this Error error) => error switch
    {
        Invalid invalid => TypedResults.Problem(new HttpValidationProblemDetails(ByField(invalid))
        {
            Status = StatusCodes.Status400BadRequest,
        }),
        Forbidden => Problem(error, StatusCodes.Status403Forbidden),
        NotFound => Problem(error, StatusCodes.Status404NotFound),
        Conflict => Problem(error, StatusCodes.Status409Conflict),
        Failure => Problem(error, StatusCodes.Status422UnprocessableEntity),
        RateLimited => Problem(error, StatusCodes.Status429TooManyRequests),
        Unavailable => Problem(error, StatusCodes.Status503ServiceUnavailable),
    };

    private static ProblemHttpResult Problem(Error error, int statusCode) =>
        TypedResults.Problem(detail: error.Message, statusCode: statusCode);

    private static Dictionary<string, string[]> ByField(Invalid invalid) =>
        invalid.Details
            .GroupBy(detail => detail.Field ?? "", detail => detail.Message)
            .ToDictionary(field => field.Key, field => field.ToArray());
}
