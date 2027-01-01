using FluentValidation;

namespace Orders;

public sealed class PlaceOrderValidator : AbstractValidator<PlaceOrder>
{
    public PlaceOrderValidator()
    {
        RuleFor(order => order.Quantity).GreaterThan(0).WithMessage("Order at least one.").WithErrorCode("quantity.min");
        RuleFor(order => order.Postcode).NotEmpty().WithMessage("Enter a postcode.").WithErrorCode("postcode.required");
    }
}
