namespace Arcwire.Results.Tests;

public class ErrorTests
{
    [Fact]
    public void A_detail_can_have_a_field_and_a_code()
    {
        Assert.Equal(new ErrorDetail(null, "message", null), new ErrorDetail("message"));
        Assert.Equal(new ErrorDetail("field", "message", null), new ErrorDetail("field", "message"));
        Assert.Equal("code", new ErrorDetail("field", "message", "code").Code);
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
}
