namespace Arcwire.Results.Tests;

public class ErrorTests
{
    [Fact]
    public void A_detail_can_have_a_field_and_a_code()
    {
        Assert.Equal(new ErrorDetail(null, "message", null), new ErrorDetail("message"));
        Assert.Equal(new ErrorDetail("field", "message", null), new ErrorDetail("field", "message"));

        var code = new ErrorCode("code", "Title");
        Assert.Same(code, new ErrorDetail("field", "message", code).Code);
        Assert.Equal(new ErrorDetail(null, "message", code), new ErrorDetail("message", code));
    }

    private sealed record StockCode(string Name) : ErrorCode($"stock.{Name}", "Stock")
    {
        public static readonly StockCode TooFew = new("too_few");
        public static readonly StockCode Discontinued = new("discontinued");
    }

    [Fact]
    public void A_code_from_a_catalogue_can_be_matched()
    {
        var error = new Conflict(new ErrorDetail("quantity", "Only 3 left.", StockCode.TooFew));

        Assert.Equal("stock.too_few", error.Details[0].Code!.Value);
        Assert.True(error.Details[0].Code == StockCode.TooFew);
        Assert.False(error.Details[0].Code == StockCode.Discontinued);
    }

    [Fact]
    public void A_string_is_enough_for_a_single_detail()
    {
        Assert.Equal(new ErrorDetail("missing"), new NotFound("missing").Detail);
        Assert.Equal([new ErrorDetail("shipped")], new Conflict("shipped").Details);
    }

    [Fact]
    public void An_error_that_may_pass_can_say_when_to_try_again()
    {
        Assert.Null(new RateLimited("slow down").RetryAfter);
        Assert.Equal(TimeSpan.FromSeconds(30), new Unavailable("down", TimeSpan.FromSeconds(30)).RetryAfter);
    }

    [Fact]
    public void Several_details_are_kept_and_their_messages_joined()
    {
        var error = new Invalid(new("quantity", "Too few."), new("postcode", "Missing."));

        Assert.Equal(["quantity", "postcode"], error.Details.Select(detail => detail.Field));
        Assert.Equal("Too few. Missing.", error.Message);
    }

    [Fact]
    public void An_error_with_no_details_throws()
    {
        Assert.Throws<ArgumentException>(() => new Invalid());
        Assert.Throws<ArgumentException>(() => new Conflict([]));
    }

    [Fact]
    public void Errors_with_the_same_details_are_equal()
    {
        Assert.Equal(new NotFound("missing"), new NotFound("missing"));
        Assert.Equal(new Invalid("one", "two"), new Invalid("one", "two"));
        Assert.Equal(new Invalid("one", "two").GetHashCode(), new Invalid("one", "two").GetHashCode());
        Assert.NotEqual(new Invalid("one", "two"), new Invalid("two", "one"));
        Assert.NotEqual<Error>(new Invalid("one"), new Conflict("one"));
    }

    [Fact]
    public void Changing_the_list_afterwards_does_not_change_the_error()
    {
        var details = new List<ErrorDetail> { "one" };
        var error = new Invalid(details);
        details.Clear();

        Assert.Single(error.Details);
    }

    [Fact]
    public void Details_are_shown_when_an_error_is_logged() =>
        Assert.Contains("Too few.", new Invalid(new ErrorDetail("quantity", "Too few.")).ToString());

    [Fact]
    public void A_null_list_throws() =>
        Assert.Throws<ArgumentNullException>(() => new Invalid((IReadOnlyList<ErrorDetail>)null!));
}
