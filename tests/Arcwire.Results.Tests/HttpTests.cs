using System.Net;
using System.Net.Http.Json;
using Arcwire.Results.AspNetCore;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc.Testing;
using Orders;

namespace Arcwire.Results.Tests;

public class HttpTests
{
    public static TheoryData<Error, int> StatusCodes => new()
    {
        { new Invalid("field", "message"), 400 },
        { new Unauthorized("message"), 401 },
        { new Forbidden("message"), 403 },
        { new NotFound("message"), 404 },
        { new Conflict("message"), 409 },
        { new Failure("message"), 422 },
        { new Unavailable("message"), 503 },
    };

    [Theory]
    [MemberData(nameof(StatusCodes), DisableDiscoveryEnumeration = true)]
    public void Each_error_has_a_status_code(Error error, int expected) =>
        Assert.Equal(expected, error.ToProblem().StatusCode);

    [Fact]
    public void Success_without_a_value_is_204()
    {
        Result<Success> result = new Success();
        Assert.IsType<NoContent>(result.ToHttpResult().Result);
    }

    [Theory]
    [InlineData("GET", "/orders/1", HttpStatusCode.OK)]
    [InlineData("GET", "/orders/9", HttpStatusCode.NotFound)]
    [InlineData("PUT", "/orders/1/quantity/3", HttpStatusCode.OK)]
    [InlineData("PUT", "/orders/1/quantity/0", HttpStatusCode.BadRequest)]
    [InlineData("PUT", "/orders/2/quantity/3", HttpStatusCode.Conflict)]
    [InlineData("PUT", "/orders/9/quantity/3", HttpStatusCode.NotFound)]
    [InlineData("DELETE", "/orders/1", HttpStatusCode.NoContent)]
    [InlineData("DELETE", "/orders/2", HttpStatusCode.Conflict)]
    [InlineData("DELETE", "/orders/9", HttpStatusCode.NotFound)]
    public async Task The_sample_returns(string method, string path, HttpStatusCode expected)
    {
        await using var app = new WebApplicationFactory<OrderService>();
        using var client = app.CreateClient();

        using var response = await client.SendAsync(
            new HttpRequestMessage(new HttpMethod(method), path), TestContext.Current.CancellationToken);

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task Validation_failures_are_returned_by_field()
    {
        await using var app = new WebApplicationFactory<OrderService>();
        using var client = app.CreateClient();

        using var response = await client.PutAsync(
            "/orders/1/quantity/0", null, TestContext.Current.CancellationToken);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(
            TestContext.Current.CancellationToken);

        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(["Order at least one."], problem!.Errors["quantity"]);
    }
}
