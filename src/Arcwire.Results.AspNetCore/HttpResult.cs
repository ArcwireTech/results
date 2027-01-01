using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Metadata;

namespace Arcwire.Results.AspNetCore;

/// <summary>
/// The response for a <see cref="Result"/>. It is a 200 with no body unless one of these methods chooses something else.
/// They only change the response for success: an error is always sent as problem details.
/// </summary>
public sealed class HttpResult : IResult, IEndpointMetadataProvider
{
    private readonly Result _result;

    internal HttpResult(Result result) => _result = result;

    /// <summary>200 with no body. This is the default.</summary>
    public Results<Ok, ErrorHttpResult> Ok() => As(() => TypedResults.Ok());

    /// <summary>201 with no body, and the URL of what was created.</summary>
    public Results<Created, ErrorHttpResult> Created(string location) => As(() => TypedResults.Created(location));

    /// <summary>202 with no body: the request was received, but the work isn't finished.</summary>
    /// <param name="location">The URL where the caller can check on it, if there is one.</param>
    public Results<Accepted, ErrorHttpResult> Accepted(string? location = null) =>
        As(() => TypedResults.Accepted(location));

    /// <summary>204, which tells the client not to expect a body.</summary>
    public Results<NoContent, ErrorHttpResult> NoContent() => As(() => TypedResults.NoContent());

    /// <summary>Any other response. Use <c>TypedResults</c> so that OpenAPI can describe it.</summary>
    public Results<TSuccess, ErrorHttpResult> As<TSuccess>(Func<TSuccess> success) where TSuccess : IResult =>
        _result.TryGetError(out var error) ? error.ToProblem() : success();

    /// <inheritdoc/>
    public Task ExecuteAsync(HttpContext httpContext) => Ok().ExecuteAsync(httpContext);

    static void IEndpointMetadataProvider.PopulateMetadata(MethodInfo method, EndpointBuilder builder) =>
        EndpointMetadata.Populate<Results<Ok, ErrorHttpResult>>(method, builder);
}

/// <summary>
/// The response for a <see cref="Result{T}"/>. It is a 200 with the value unless one of these methods chooses
/// something else. They only change the response for success: an error is always sent as problem details.
/// </summary>
public sealed class HttpResult<T> : IResult, IEndpointMetadataProvider where T : notnull
{
    private readonly Result<T> _result;

    internal HttpResult(Result<T> result) => _result = result;

    /// <summary>200 with the value. This is the default.</summary>
    public Results<Ok<T>, ErrorHttpResult> Ok() => As(value => TypedResults.Ok(value));

    /// <summary>201 with the value, and the URL of what was created.</summary>
    public Results<Created<T>, ErrorHttpResult> Created(Func<T, string> location) =>
        As(value => TypedResults.Created(location(value), value));

    /// <summary>202 with the value: the request was received, but the work isn't finished.</summary>
    /// <param name="location">The URL where the caller can check on it, if there is one.</param>
    public Results<Accepted<T>, ErrorHttpResult> Accepted(Func<T, string>? location = null) =>
        As(value => TypedResults.Accepted(location?.Invoke(value), value));

    /// <summary>204, leaving the value out.</summary>
    public Results<NoContent, ErrorHttpResult> NoContent() => As(_ => TypedResults.NoContent());

    /// <summary>Any other response, such as a file. Use <c>TypedResults</c> so that OpenAPI can describe it.</summary>
    public Results<TSuccess, ErrorHttpResult> As<TSuccess>(Func<T, TSuccess> success) where TSuccess : IResult =>
        _result.TryGet(out var value, out var error) ? success(value) : error.ToProblem();

    /// <inheritdoc/>
    public Task ExecuteAsync(HttpContext httpContext) => Ok().ExecuteAsync(httpContext);

    static void IEndpointMetadataProvider.PopulateMetadata(MethodInfo method, EndpointBuilder builder) =>
        EndpointMetadata.Populate<Results<Ok<T>, ErrorHttpResult>>(method, builder);
}
