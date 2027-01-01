using System.Globalization;
using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc;

namespace Arcwire.Results.AspNetCore;

/// <summary>Writes an <see cref="Error"/> as a problem details response.</summary>
public sealed class ErrorHttpResult : IResult, IEndpointMetadataProvider, IStatusCodeHttpResult, IValueHttpResult<ErrorResponse>
{
    private static readonly int[] StatusCodesUsed =
    [
        StatusCodes.Status400BadRequest,
        StatusCodes.Status403Forbidden,
        StatusCodes.Status404NotFound,
        StatusCodes.Status409Conflict,
        StatusCodes.Status422UnprocessableEntity,
        StatusCodes.Status429TooManyRequests,
        StatusCodes.Status503ServiceUnavailable,
    ];

    internal ErrorHttpResult(Error error)
    {
        (StatusCode, var code, var details, RetryAfter) = error switch
        {
            Invalid e => (StatusCodes.Status400BadRequest, (IErrorCode?)null, e.Details, (TimeSpan?)null),
            Conflict e => (StatusCodes.Status409Conflict, null, e.Details, null),
            Forbidden e => (StatusCodes.Status403Forbidden, e.Code, [], null),
            NotFound e => (StatusCodes.Status404NotFound, e.Code, [], null),
            Failure e => (StatusCodes.Status422UnprocessableEntity, e.Code, [], null),
            RateLimited e => (StatusCodes.Status429TooManyRequests, e.Code, [], e.RetryAfter),
            Unavailable e => (StatusCodes.Status503ServiceUnavailable, e.Code, [], e.RetryAfter),
        };

        Value = new ErrorResponse
        {
            Status = StatusCode,
            Title = code?.Title,
            Detail = error.Message,
            Code = code?.Value,
            Errors =
            [
                .. details.Select(detail => new ErrorResponseItem(
                    FieldName.ToJson(detail.Field), detail.Message, detail.Code?.Value, detail.Code?.Title)),
            ],
        };
    }

    /// <summary>The status code for the error.</summary>
    public int StatusCode { get; }

    /// <summary>Sent as the <c>Retry-After</c> header, if the error has one.</summary>
    public TimeSpan? RetryAfter { get; }

    /// <summary>The body of the response.</summary>
    public ErrorResponse Value { get; }

    int? IStatusCodeHttpResult.StatusCode => StatusCode;

    /// <inheritdoc/>
    public Task ExecuteAsync(HttpContext httpContext)
    {
        if (RetryAfter is { } wait)
        {
            // The header is in whole seconds. Rounding up means nobody is told to come back too early.
            var seconds = Math.Max(0, Math.Ceiling(wait.TotalSeconds));
            httpContext.Response.Headers.RetryAfter = seconds.ToString("F0", CultureInfo.InvariantCulture);
        }

        // These go out as extensions because a controller's problem details writer copies the
        // standard properties and the extensions, and would drop a property of a derived type.
        var problem = new ProblemDetails { Status = Value.Status, Title = Value.Title, Detail = Value.Detail };

        if (Value.Code is not null)
        {
            problem.Extensions["code"] = Value.Code;
        }

        if (Value.Errors.Count > 0)
        {
            problem.Extensions["errors"] = Value.Errors;
        }

        return TypedResults.Problem(problem).ExecuteAsync(httpContext);
    }

    static void IEndpointMetadataProvider.PopulateMetadata(MethodInfo method, EndpointBuilder builder)
    {
        foreach (var statusCode in StatusCodesUsed)
        {
            builder.Metadata.Add(new ProducesResponseTypeMetadata(
                statusCode, typeof(ErrorResponse), ["application/problem+json"]));
        }
    }
}
