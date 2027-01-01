using Arcwire.Results;

namespace Orders;

// The catalogue of what can go wrong with an order. Each code says which error it fits.
public static class OrderCodes
{
    public static readonly ErrorCode<Conflict> AlreadyShipped =
        new("orders.already_shipped", "The order has already shipped");

    public static readonly ErrorCode<Invalid> QuantityTooLow =
        new("orders.quantity_too_low", "The quantity is too low");

    public static readonly ErrorCode<NotFound> NoSuchOrder =
        new("orders.no_such_order", "The order doesn't exist");
}
