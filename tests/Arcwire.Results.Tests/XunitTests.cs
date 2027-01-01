using Arcwire.Results.Xunit;
using Xunit.Sdk;

namespace Arcwire.Results.Tests;

public class XunitTests
{
    private sealed record TooLate(int OrderId) : Conflict("Too late.")
    {
        public override int EventId => 2004;
    }

    private static readonly Result<int> Failed = new TooLate(2);

    [Fact]
    public void A_success_returns_its_value()
    {
        Assert.Equal(42, Assert.Success((Result<int>)42));
        Assert.Success(Result.Success);
    }

    [Fact]
    public void An_error_is_returned_as_its_own_type()
    {
        Assert.Equal(2, Assert.Error<TooLate>(Failed).OrderId);
        Assert.Equal(new TooLate(2), Assert.Error<Conflict>(Failed));
        Assert.Error<NotFound>((Result)new NotFound("missing"));
    }

    [Fact]
    public void A_failed_assertion_says_what_the_result_was()
    {
        var success = Assert.Throws<XunitException>(() => Assert.Success(Failed));
        Assert.Contains("Expected: a success", success.Message);
        Assert.Contains("TooLate { Message = Too late.", success.Message);

        var error = Assert.Throws<XunitException>(() => Assert.Error<NotFound>(Failed));
        Assert.Contains("Expected: NotFound", error.Message);

        Assert.Contains("42", Assert.Throws<XunitException>(() => Assert.Error<Error>((Result<int>)42)).Message);
        Assert.Contains("TooLate", Assert.Throws<XunitException>(() => Assert.Success((Result)new TooLate(2))).Message);
        Assert.Contains("empty", Assert.Throws<XunitException>(() => Assert.Success(default(Result<int>))).Message);
    }

    // Why the assertions exist: a result is a struct, so its type is never the type of what it holds.
    [Fact]
    public void The_built_in_type_check_does_not_look_inside_a_result() =>
        Assert.Throws<IsTypeException>(() => Assert.IsType<TooLate>(Failed));
}
