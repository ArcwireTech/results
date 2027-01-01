using Arcwire.Results.FluentValidation;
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

    private readonly PlaceOrderValidator _validator = new();

    [Fact]
    public void Valid_input_is_returned()
    {
        var order = new PlaceOrder(1, "AB1 2CD");
        Assert.Same(order, _validator.Check(order).Value);
    }

    [Fact]
    public void Every_failure_is_returned_together()
    {
        var invalid = Assert.IsType<Invalid>(_validator.Check(new PlaceOrder(0, "")).Value);

        Assert.Equal(["Quantity", "Postcode"], invalid.Details.Select(detail => detail.Field));
        Assert.Equal("quantity.min", invalid.Details[0].Code!.Value);
    }

    [Fact]
    public void A_rule_can_use_a_code_from_a_catalogue()
    {
        var code = new ErrorCode<Invalid>("quantity.min", "Too few");
        var validator = new InlineValidator<PlaceOrder>();
        validator.RuleFor(order => order.Quantity).GreaterThan(0).WithErrorCode(code).WithMessage("Order more.");

        var invalid = Assert.IsType<Invalid>(validator.Check(new PlaceOrder(0, "")).Value);
        Assert.Equal(new Invalid(new ErrorDetail("Quantity", "Order more.")).WithErrorCode(code), invalid);
    }

    [Fact]
    public void A_failure_added_without_a_code_has_none()
    {
        var validator = new InlineValidator<PlaceOrder>();
        validator.RuleFor(order => order.Quantity).Custom((_, context) => context.AddFailure("No."));

        var invalid = Assert.IsType<Invalid>(validator.Check(new PlaceOrder(0, "")).Value);
        Assert.Null(Assert.Single(invalid.Details).Code);
    }

    [Fact]
    public void A_warning_does_not_fail_the_check()
    {
        Assert.IsType<PlaceOrder>(_validator.Check(new PlaceOrder(500, "AB1 2CD")).Value);

        var invalid = Assert.IsType<Invalid>(_validator.Check(new PlaceOrder(500, "")).Value);
        Assert.Equal("Postcode", Assert.Single(invalid.Details).Field);
    }

    [Fact]
    public void A_rule_on_the_whole_object_has_no_field()
    {
        var validator = new InlineValidator<PlaceOrder>();
        validator.RuleFor(order => order).Must(_ => false);

        var invalid = Assert.IsType<Invalid>(validator.Check(new PlaceOrder(1, "")).Value);
        Assert.Null(Assert.Single(invalid.Details).Field);
    }

    [Fact]
    public async Task Async_rules_are_supported()
    {
        var cancellation = TestContext.Current.CancellationToken;

        Assert.IsType<PlaceOrder>((await new AsyncValidator().CheckAsync(new PlaceOrder(1, ""), cancellation)).Value);
        Assert.IsType<Invalid>((await new AsyncValidator().CheckAsync(new PlaceOrder(0, ""), cancellation)).Value);
    }
}
