namespace Arcwire.Results.Tests;

public class ErrorTests
{
    private static readonly ErrorCode<Error> AnyError = new("any");

    // A code for several errors.
    private sealed record StockCode(string Value, string? Title = null) : IErrorCode<Conflict>, IErrorCode<Invalid>;

    private static readonly StockCode TooFew = new("stock.too_few", "Not enough stock");

    public static TheoryData<Error> ErrorsWithACode => new()
    {
        new Invalid("message").WithDetail("detail", AnyError),
        new Conflict("message").WithDetail("detail", AnyError),
        new NotFound("message").WithCode(AnyError),
        new Forbidden("message").WithCode(AnyError),
        new Failure("message").WithCode(AnyError),
        new RateLimited("message").WithCode(AnyError),
        new Unavailable("message").WithCode(AnyError),
    };

    public static TheoryData<Error> ErrorsWithoutACode => new()
    {
        new Invalid("message").WithDetail("detail"),
        new Conflict("message"),
        new NotFound("message"),
        new Forbidden("message"),
        new Failure("message"),
        new RateLimited("message"),
        new Unavailable("message"),
    };

    [Theory]
    [MemberData(nameof(ErrorsWithACode), DisableDiscoveryEnumeration = true)]
    public void Every_error_can_have_a_code(Error error)
    {
        Assert.True(error.HasCode(AnyError));
        Assert.False(error.HasCode(TooFew));
        Assert.Equal("message", error.Message);
    }

    [Theory]
    [MemberData(nameof(ErrorsWithoutACode), DisableDiscoveryEnumeration = true)]
    public void A_code_is_optional(Error error) => Assert.False(error.HasCode(AnyError));

    [Fact]
    public void Details_are_kept_in_order()
    {
        var error = new Invalid()
            .WithDetail("quantity", "Too many.", TooFew)
            .WithDetail("postcode", "Missing.")
            .WithDetail("Closed.", AnyError)
            .WithDetail("Full.");

        Assert.Equal(["quantity", "postcode", null, null], error.Details.Select(detail => detail.Field));
        Assert.Equal(["Too many.", "Missing.", "Closed.", "Full."], error.Details.Select(detail => detail.Message));
        Assert.Equal([TooFew, null, AnyError, null], error.Details.Select(detail => detail.Code));
        Assert.True(error.HasCode(TooFew));
    }

    [Fact]
    public void Adding_to_an_error_does_not_change_the_original()
    {
        var conflict = new Conflict("message");
        var missing = new NotFound("message");

        _ = conflict.WithDetail("detail");
        _ = missing.WithCode(AnyError);

        Assert.Empty(conflict.Details);
        Assert.Null(missing.Code);
    }

    [Fact]
    public void An_error_that_may_pass_can_say_when_to_try_again()
    {
        var wait = TimeSpan.FromSeconds(30);

        Assert.Null(new RateLimited("slow down").RetryAfter);
        Assert.Equal(wait, new RateLimited("slow down", wait).WithCode(AnyError).RetryAfter);
        Assert.Equal(wait, new Unavailable("down", wait).WithCode(AnyError).RetryAfter);
    }

    [Fact]
    public void Errors_with_the_same_content_are_equal()
    {
        static Invalid Two(string first, string second) => new Invalid().WithDetail(first).WithDetail(second);

        Assert.Equal(new NotFound("missing"), new NotFound("missing"));
        Assert.NotEqual(new NotFound("missing"), new NotFound("missing").WithCode(AnyError));
        Assert.Equal(Two("one", "two"), Two("one", "two"));
        Assert.Equal(Two("one", "two").GetHashCode(), Two("one", "two").GetHashCode());
        Assert.NotEqual(Two("one", "two"), Two("two", "one"));
        Assert.NotEqual<Error>(new Invalid("one"), new Conflict("one"));
    }

    [Fact]
    public void Details_are_shown_when_an_error_is_logged() =>
        Assert.Contains("Too few.", new Invalid().WithDetail("quantity", "Too few.").ToString());
}
