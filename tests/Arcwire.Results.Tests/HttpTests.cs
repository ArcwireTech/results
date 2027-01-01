using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Arcwire.Results.AspNetCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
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

    public static TheoryData<IResult, int, string?, string> Successes
    {
        get
        {
            Result<int> value = 5;
            var (http, empty) = (value.ToHttp(), Result.Success.ToHttp());

            return new()
            {
                { http, 200, null, "5" },
                { http.Ok(), 200, null, "5" },
                { http.Created(id => $"/orders/{id}"), 201, "/orders/5", "5" },
                { http.Accepted(), 202, null, "5" },
                { http.Accepted(id => $"/jobs/{id}"), 202, "/jobs/5", "5" },
                { http.NoContent(), 204, null, "" },
                { http.As(id => TypedResults.Text($"Order {id}")), 200, null, "Order 5" },
                { empty, 200, null, "" },
                { empty.Ok(), 200, null, "" },
                { empty.Created("/orders/5"), 201, "/orders/5", "" },
                { empty.Accepted(), 202, null, "" },
                { empty.Accepted("/jobs/5"), 202, "/jobs/5", "" },
                { empty.NoContent(), 204, null, "" },
                { empty.As(() => TypedResults.Text("Done")), 200, null, "Done" },
            };
        }
    }

    [Theory]
    [MemberData(nameof(Successes), DisableDiscoveryEnumeration = true)]
    public async Task The_success_response_can_be_chosen(IResult result, int status, string? location, string body)
    {
        var (response, actual) = await Send(result);

        Assert.Equal(status, response.StatusCode);
        Assert.Equal(location, (string?)response.Headers.Location);
        Assert.Equal(body, actual);
    }

    [Fact]
    public async Task An_error_is_never_sent_as_the_chosen_success()
    {
        Result<int> value = new NotFound("message");
        Result empty = new NotFound("message");
        var (http, none) = (value.ToHttp(), empty.ToHttp());
        static string Fail(int id) => throw new InvalidOperationException("Only for success.");

        foreach (var result in new IResult[]
        {
            http, http.Ok(), http.Created(Fail), http.Accepted(Fail), http.NoContent(), http.As(id => TypedResults.Text(Fail(id))),
            none, none.Ok(), none.Created("/"), none.Accepted(), none.NoContent(), none.As(() => TypedResults.Text(Fail(0))),
        })
        {
            Assert.Equal(404, (await Send(result)).Response.StatusCode);
        }
    }

    [Theory]
    [InlineData("GET", "/orders/1", HttpStatusCode.OK)]
    [InlineData("GET", "/orders/9", HttpStatusCode.NotFound)]
    [InlineData("PUT", "/orders/1/quantity/3", HttpStatusCode.OK)]
    [InlineData("PUT", "/orders/1/quantity/0", HttpStatusCode.BadRequest)]
    [InlineData("PUT", "/orders/2/quantity/3", HttpStatusCode.Conflict)]
    [InlineData("PUT", "/orders/9/quantity/3", HttpStatusCode.NotFound)]
    [InlineData("POST", "/orders/1/shipment", HttpStatusCode.OK)]
    [InlineData("POST", "/orders/2/shipment", HttpStatusCode.OK)]
    [InlineData("POST", "/orders/9/shipment", HttpStatusCode.NotFound)]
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
    public async Task The_sample_places_a_valid_order()
    {
        await using var app = new WebApplicationFactory<OrderService>();
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/orders", new PlaceOrder(3, "AB1 2CD"), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/orders/3", response.Headers.Location?.ToString());
        Assert.Equal(
            new Order(3, 3, "AB1 2CD"),
            await client.GetFromJsonAsync<Order>("/orders/3", TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task The_sample_returns_everything_that_is_wrong_with_an_order()
    {
        await using var app = new WebApplicationFactory<OrderService>();
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync(
            "/orders", new PlaceOrder(0, ""), TestContext.Current.CancellationToken);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("InvalidOrder", body!.Code);
        Assert.Equal(
            [
                new ErrorResponseItem("quantity", "Order at least one.", "quantity.min"),
                new ErrorResponseItem("postcode", "Enter a postcode.", "postcode.required"),
            ],
            body.Errors);

        using var missing = await client.GetAsync("/orders/3", TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Every_detail_is_in_the_body()
    {
        var (response, body) = await Execute(new Conflict("We can't place this order.")
            .WithDetail("quantity", "Only 3 left.", "stock")
            .WithDetail("Closed today."));

        Assert.Equal(409, response.StatusCode);
        Assert.Equal("application/problem+json", response.ContentType);
        Assert.Equal("Conflict", (string?)body["title"]);
        Assert.Equal("We can't place this order.", (string?)body["detail"]);
        Assert.Equal(
            """[{"field":"quantity","message":"Only 3 left.","code":"stock"},{"message":"Closed today."}]""",
            body["errors"]!.ToJsonString());
    }

    [Fact]
    public async Task The_code_is_always_sent_and_details_only_if_there_are_any()
    {
        foreach (var (error, code) in new (Error, string)[] { (new AlreadyShipped(2), "AlreadyShipped"), (new NotFound("message"), "NotFound") })
        {
            var (_, body) = await Execute(error);

            Assert.Equal(code, (string?)body["code"]);
            Assert.Equal(["code", "detail", "status", "title", "type"], body.AsObject().Select(property => property.Key).Order());
        }
    }

    [Theory]
    [InlineData("Quantity", "quantity")]
    [InlineData("quantity", "quantity")]
    [InlineData("Lines[0].Sku", "lines[0].sku")]
    [InlineData("SKU[0]", "sku[0]")]
    [InlineData("Prices[GBP].Amount", "prices[GBP].amount")]
    public void Field_names_match_the_json(string field, string expected) =>
        Assert.Equal(expected, new Invalid().WithDetail(field, "message").ToProblem().Value.Errors[0].Field);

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
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal([new ErrorResponseItem("quantity", "Only 3 left.", "stock")], body!.Errors);
    }

    [Theory]
    [InlineData("/orders/{id}", "get", "200")]
    [InlineData("/orders", "post", "201")]
    public async Task OpenApi_describes_the_success_and_the_errors(string path, string method, string success)
    {
        await using var app = new WebApplicationFactory<OrderService>();
        using var client = app.CreateClient();

        var document = JsonNode.Parse(
            await client.GetStringAsync("/openapi/v1.json", TestContext.Current.CancellationToken))!;
        var responses = document["paths"]![path]![method]!["responses"]!.AsObject();

        Assert.Equal([success, "400", "403", "404", "409", "422", "429", "503"], responses.Select(r => r.Key).Order());
        Assert.NotNull(document["components"]!["schemas"]!["ErrorResponse"]!["properties"]!["errors"]);
    }

    [Fact]
    public async Task A_result_without_a_value_describes_its_responses()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        await using var app = builder.Build();
        app.MapPost("/", () => Result.Success.ToHttp());
        await app.StartAsync(TestContext.Current.CancellationToken);

        var endpoint = Assert.Single(app.Services.GetRequiredService<EndpointDataSource>().Endpoints);

        Assert.Equal(
            [200, 400, 403, 404, 409, 422, 429, 503],
            endpoint.Metadata.OfType<IProducesResponseTypeMetadata>().Select(response => response.StatusCode).Order());
    }

    private static async Task<(HttpResponse Response, JsonNode Body)> Execute(Error error)
    {
        var (response, body) = await Send(error.ToProblem());
        return (response, JsonNode.Parse(body)!);
    }

    private static async Task<(HttpResponse Response, string Body)> Send(IResult result)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider(),
        };
        context.Response.Body = new MemoryStream();

        await result.ExecuteAsync(context);

        context.Response.Body.Position = 0;
        return (context.Response, await new StreamReader(context.Response.Body).ReadToEndAsync());
    }
}
