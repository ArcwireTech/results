using Arcwire.Results.FluentValidation;
using Arcwire.Results.Xunit;
using FluentValidation;

namespace Arcwire.Results.Tests;

public class FluentValidationTests
{
    private sealed record PlaceOrder(int Quantity, string Postcode);

    private sealed class PlaceOrderValidator : AbstractValidator<PlaceOrder>
    {
        public PlaceOrderValidator()
        {
            RuleFor(order => order.Quantity).GreaterThan(0).WithErrorCode("quantity.min");
            RuleFor(order => order.Quantity).LessThan(100).WithSeverity(Severity.Warning);
            RuleFor(order => order.Postcode).NotEmpty();
        }
    }

    private sealed class AsyncValidator : AbstractValidator<PlaceOrder>
    {
        public AsyncValidator() =>
            RuleFor(order => order.Quantity).MustAsync((quantity, _) => Task.FromResult(quantity > 0));
    }

    private sealed record InvalidOrder() : Invalid("The order isn't valid.")
    {
        public override int EventId => 2003;
    }

    private readonly PlaceOrderValidator _validator = new();

    [Fact]
    public void Valid_input_is_returned()
    {
        var order = new PlaceOrder(1, "AB1 2CD");
        Assert.Same(order, Assert.Success(_validator.Check(order)));
    }

    [Fact]
    public void Every_failure_is_returned_together()
    {
        var invalid = Assert.Error<Invalid>(_validator.Check(new PlaceOrder(0, "")));

        Assert.Equal(["Quantity", "Postcode"], invalid.Details.Select(detail => detail.Field));
        Assert.Equal("quantity.min", invalid.Details[0].Code);
    }

    [Fact]
    public async Task Failures_can_be_added_to_an_error_of_your_own()
    {
        var order = new PlaceOrder(0, "");

        var invalid = Assert.Error<InvalidOrder>(_validator.Check(order, new InvalidOrder()));
        Assert.Equal(2, invalid.Details.Count);
        Assert.Equal(invalid, Assert.Error<InvalidOrder>(
            await _validator.CheckAsync(order, new InvalidOrder(), TestContext.Current.CancellationToken)));

        Assert.Success(_validator.Check(new PlaceOrder(1, "AB1 2CD"), new InvalidOrder()));
    }

    [Fact]
    public void A_failure_added_without_a_code_has_none()
    {
        var validator = new InlineValidator<PlaceOrder>();
        validator.RuleFor(order => order.Quantity).Custom((_, context) => context.AddFailure("No."));

        var invalid = Assert.Error<Invalid>(validator.Check(new PlaceOrder(0, "")));
        Assert.Null(Assert.Single(invalid.Details).Code);
    }

    [Fact]
    public void A_warning_does_not_fail_the_check()
    {
        Assert.Success(_validator.Check(new PlaceOrder(500, "AB1 2CD")));

        var invalid = Assert.Error<Invalid>(_validator.Check(new PlaceOrder(500, "")));
        Assert.Equal("Postcode", Assert.Single(invalid.Details).Field);
    }

    [Fact]
    public void A_rule_on_the_whole_object_has_no_field()
    {
        var validator = new InlineValidator<PlaceOrder>();
        validator.RuleFor(order => order).Must(_ => false);

        var invalid = Assert.Error<Invalid>(validator.Check(new PlaceOrder(1, "")));
        Assert.Null(Assert.Single(invalid.Details).Field);
    }

    [Fact]
    public async Task Async_rules_are_supported()
    {
        var cancellation = TestContext.Current.CancellationToken;

        Assert.Success((await new AsyncValidator().CheckAsync(new PlaceOrder(1, ""), cancellation)));
        Assert.Error<Invalid>((await new AsyncValidator().CheckAsync(new PlaceOrder(0, ""), cancellation)));
    }
}
