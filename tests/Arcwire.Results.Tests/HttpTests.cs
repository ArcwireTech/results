using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Arcwire.Results.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Orders;

namespace Arcwire.Results.Tests;

public class HttpTests
{
    public static TheoryData<Error, int> StatusCodes => new()
    {
        { new Invalid("message"), 400 },
        { new Forbidden("message"), 403 },
        { new NotFound("message"), 404 },
        { new Conflict("message"), 409 },
        { new Failure("message"), 422 },
        { new RateLimited("message"), 429 },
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
    public async Task Every_detail_is_in_the_body()
    {
        var (response, body) = await Execute(new Conflict(new("quantity", "Only 3 left.", "stock"), "Closed today."));

        Assert.Equal(409, response.StatusCode);
        Assert.Equal("application/problem+json", response.ContentType);
        Assert.Equal("Conflict", (string?)body["title"]);
        Assert.Equal("Only 3 left. Closed today.", (string?)body["detail"]);
        Assert.Equal(
            """[{"field":"quantity","message":"Only 3 left.","code":"stock"},{"message":"Closed today."}]""",
            body["errors"]!.ToJsonString());
    }

    [Theory]
    [InlineData("Quantity", "quantity")]
    [InlineData("quantity", "quantity")]
    [InlineData("Lines[0].Sku", "lines[0].sku")]
    [InlineData("SKU[0]", "sku[0]")]
    [InlineData("Prices[GBP].Amount", "prices[GBP].amount")]
    public void Field_names_match_the_json(string field, string expected) =>
        Assert.Equal(expected, new Invalid(new ErrorDetail(field, "message")).ToProblem().Value.Errors[0].Field);

    [Fact]
    public async Task Retry_after_is_sent_in_whole_seconds_when_it_is_known()
    {
        var (limited, _) = await Execute(new RateLimited("Slow down.", TimeSpan.FromSeconds(1.2)));
        var (unavailable, _) = await Execute(new Unavailable("Down."));

        Assert.Equal("2", limited.Headers.RetryAfter);
        Assert.Equal(0, unavailable.Headers.RetryAfter.Count);
    }

    [Fact]
    public async Task A_controller_returns_the_same_body()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddControllers().AddApplicationPart(typeof(ConflictController).Assembly);
        await using var app = builder.Build();
        app.MapControllers();
        await app.StartAsync(TestContext.Current.CancellationToken);

        var response = await app.GetTestClient().GetAsync("/conflict", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<ErrorProblemDetails>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal([new ErrorProblemItem("quantity", "Only 3 left.", "stock")], body!.Errors);
    }

    [Fact]
    public async Task OpenApi_describes_the_errors()
    {
        await using var app = new WebApplicationFactory<OrderService>();
        using var client = app.CreateClient();

        var document = JsonNode.Parse(
            await client.GetStringAsync("/openapi/v1.json", TestContext.Current.CancellationToken))!;
        var responses = document["paths"]!["/orders/{id}"]!["get"]!["responses"]!.AsObject();

        Assert.Equal(["200", "400", "403", "404", "409", "422", "429", "503"], responses.Select(r => r.Key).Order());
        Assert.NotNull(document["components"]!["schemas"]!["ErrorProblemDetails"]!["properties"]!["errors"]);
    }

    private static async Task<(HttpResponse Response, JsonNode Body)> Execute(Error error)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
        };
        context.Response.Body = new MemoryStream();

        await error.ToProblem().ExecuteAsync(context);

        context.Response.Body.Position = 0;
        return (context.Response, JsonNode.Parse(context.Response.Body)!);
    }
}
