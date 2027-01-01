using Microsoft.Extensions.Logging;

namespace Arcwire.Results.Tests;

public class ErrorTests
{
    private sealed record AlreadyShipped(int OrderId) : Conflict($"Order {OrderId} has already shipped.")
    {
        public override int EventId => 2001;
    }

    private sealed record OutOfStock() : Conflict("None left.")
    {
        public override string Code => "orders.out_of_stock";

        public override int EventId => 2002;

        public override LogLevel Severity => LogLevel.Critical;
    }

    private union CancelResult(Success, NotFound, AlreadyShipped);

    [Fact]
    public void The_code_is_the_name_of_the_type_unless_it_is_overridden()
    {
        Assert.Equal("NotFound", new NotFound("message").Code);
        Assert.Equal("AlreadyShipped", new AlreadyShipped(2).Code);
        Assert.Equal("orders.out_of_stock", new OutOfStock().Code);
    }

    [Fact]
    public void Every_error_has_an_event_id_and_a_severity()
    {
        Assert.Equal(
            [
                (400, LogLevel.Information), (403, LogLevel.Information), (404, LogLevel.Information), (409, LogLevel.Information),
                (422, LogLevel.Warning), (429, LogLevel.Warning), (503, LogLevel.Error),
                (2001, LogLevel.Information), (2002, LogLevel.Critical),
            ],
            new Error[]
            {
                new Invalid(), new Forbidden("message"), new NotFound("message"), new Conflict("message"),
                new Failure("message"), new RateLimited("message"), new Unavailable("message"),
                new AlreadyShipped(2), new OutOfStock(),
            }.Select(error => (error.EventId, error.Severity)));
    }

    [Fact]
    public void A_specific_error_is_handled_by_its_parent()
    {
        static string Describe(Result result) => result switch
        {
            Success => "success",
            Conflict => "conflict",
            Error => "another error",
        };

        Assert.Equal("conflict", Describe(new AlreadyShipped(2)));
        Assert.Equal("another error", Describe(new NotFound("message")));
    }

    [Fact]
    public void A_specific_error_can_be_handled_on_its_own()
    {
        Result result = new AlreadyShipped(2);
        CancelResult cancelled = new AlreadyShipped(3);

        Assert.Equal(2, result is AlreadyShipped shipped ? shipped.OrderId : 0);
        Assert.Equal(3, cancelled switch { Success => 0, NotFound => 0, AlreadyShipped error => error.OrderId });
    }

    [Fact]
    public void A_specific_error_keeps_its_type_when_a_detail_is_added()
    {
        var error = new AlreadyShipped(2).WithDetail("quantity", "Too late.");

        Assert.Equal("AlreadyShipped", error.Code);
        Assert.Single(error.Details);
    }

    [Fact]
    public void Details_are_kept_in_order()
    {
        var error = new Invalid()
            .WithDetail("quantity", "Too many.", "quantity.max")
            .WithDetail("postcode", "Missing.")
            .WithDetail("Closed.");

        Assert.Equal(["quantity", "postcode", null], error.Details.Select(detail => detail.Field));
        Assert.Equal(["Too many.", "Missing.", "Closed."], error.Details.Select(detail => detail.Message));
        Assert.Equal(["quantity.max", null, null], error.Details.Select(detail => detail.Code));
    }

    [Fact]
    public void Adding_a_detail_does_not_change_the_original()
    {
        var conflict = new Conflict("message");
        _ = conflict.WithDetail("detail");

        Assert.Empty(conflict.Details);
    }

    [Fact]
    public void An_error_that_may_pass_can_say_when_to_try_again()
    {
        var wait = TimeSpan.FromSeconds(30);

        Assert.Null(new RateLimited("slow down").RetryAfter);
        Assert.Equal(wait, new RateLimited("slow down", wait).RetryAfter);
        Assert.Equal(wait, new Unavailable("down", wait).RetryAfter);
    }

    [Fact]
    public void Errors_with_the_same_type_and_content_are_equal()
    {
        static Invalid Two(string first, string second) => new Invalid().WithDetail(first).WithDetail(second);

        Assert.Equal(new NotFound("missing"), new NotFound("missing"));
        Assert.Equal(Two("one", "two"), Two("one", "two"));
        Assert.Equal(Two("one", "two").GetHashCode(), Two("one", "two").GetHashCode());
        Assert.NotEqual(Two("one", "two"), Two("two", "one"));
        Assert.NotEqual<Error>(new Invalid("one"), new Conflict("one"));
        Assert.NotEqual(new Conflict("Order 2 has already shipped."), new AlreadyShipped(2));
    }

    [Fact]
    public void Everything_about_an_error_is_shown_when_it_is_logged()
    {
        Assert.Contains("Too few.", new Invalid().WithDetail("quantity", "Too few.").ToString());
        Assert.Contains("OrderId = 2", new AlreadyShipped(2).ToString());
    }
}
