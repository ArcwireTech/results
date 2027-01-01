namespace Arcwire.Results.Tests;

public class ErrorTests
{
    private static readonly ErrorCode<Error> AnyError = new("any");

    // A code for several errors.
    private sealed record StockCode(string Value, string? Title = null) : IErrorCode<Conflict>, IErrorCode<Invalid>;

    private static readonly StockCode TooFew = new("stock.too_few", "Not enough stock");

    public static TheoryData<Error> ErrorsWithACode => new()
    {
        new Invalid("message").WithErrorCode(AnyError),
        new Conflict("message").WithErrorCode(AnyError),
        new NotFound("message").WithErrorCode(AnyError),
        new Forbidden("message").WithErrorCode(AnyError),
        new Failure("message").WithErrorCode(AnyError),
        new RateLimited("message").WithErrorCode(AnyError),
        new Unavailable("message").WithErrorCode(AnyError),
    };

    [Theory]
    [MemberData(nameof(ErrorsWithACode), DisableDiscoveryEnumeration = true)]
    public void Every_error_can_have_a_code(Error error)
    {
        Assert.True(error.HasErrorCode(AnyError));
        Assert.False(error.HasErrorCode(TooFew));
        Assert.Equal("message", error.Message);
    }

    [Fact]
    public void A_code_goes_on_the_last_detail()
    {
        var error = new Invalid(new ErrorDetail("quantity", "Too many."))
            .WithErrorCode(TooFew)
            .And(new ErrorDetail("postcode", "Missing."))
            .And("Closed.")
            .WithErrorCode(AnyError);

        Assert.Equal([TooFew, null, AnyError], error.Details.Select(detail => detail.Code));
        Assert.Equal("Too many. Missing. Closed.", error.Message);
        Assert.True(error.HasErrorCode(TooFew));
    }

    [Fact]
    public void Adding_a_code_keeps_the_rest_of_the_error()
    {
        var wait = TimeSpan.FromSeconds(30);

        Assert.Equal(wait, new RateLimited("slow down", wait).WithErrorCode(AnyError).RetryAfter);
        Assert.NotEqual(new NotFound("missing"), new NotFound("missing").WithErrorCode(AnyError));
        Assert.Equal(new Conflict("x").WithErrorCode(TooFew), new Conflict("x").WithErrorCode(TooFew));
    }

    [Fact]
    public void A_detail_can_have_a_field()
    {
        Assert.Equal(new ErrorDetail(null, "message"), new ErrorDetail("message"));
        Assert.Equal("field", new ErrorDetail("field", "message").Field);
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
