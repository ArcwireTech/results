using Arcwire.Results;

namespace Orders;

// The catalogue of everything that can go wrong with an order. Inheriting gives them all the same prefix.
public sealed record OrderErrorCode(string Name, string Title) : ErrorCode($"orders.{Name}", Title)
{
    public static readonly OrderErrorCode AlreadyShipped = new("already_shipped", "The order has already shipped");
    public static readonly OrderErrorCode QuantityTooLow = new("quantity_too_low", "The quantity is too low");
}
