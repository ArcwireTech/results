using Arcwire.Results;

namespace Orders;

public sealed class OrderService
{
    private readonly Dictionary<int, Order> _orders = new()
    {
        [1] = new Order(1, Quantity: 2),
        [2] = new Order(2, Quantity: 5, Shipped: true),
    };

    public Result<Order> Get(int id) =>
        _orders.TryGetValue(id, out var order) ? order : NoSuchOrder(id);

    public Result<Order> Place(int quantity)
    {
        if (quantity < 1)
        {
            return new Invalid().WithDetail("quantity", "Order at least one.", OrderCodes.QuantityTooLow);
        }

        var order = new Order(_orders.Keys.Max() + 1, quantity);
        _orders.Add(order.Id, order);
        return order;
    }

    // Nothing to return, so this is a Result with no type.
    public Result Ship(int id)
    {
        if (!Get(id).TryGet(out var order, out var error))
        {
            return error;
        }

        if (order.Shipped)
        {
            return AlreadyShipped(id);
        }

        _orders[id] = order with { Shipped = true };
        return Result.Success;
    }

    public Result<Order> ChangeQuantity(int id, int quantity)
    {
        if (quantity < 1)
        {
            return new Invalid().WithDetail("quantity", "Order at least one.", OrderCodes.QuantityTooLow);
        }

        if (!Get(id).TryGet(out var order, out var error))
        {
            return error;
        }

        return order.Shipped
            ? AlreadyShipped(id)
            : _orders[id] = order with { Quantity = quantity };
    }

    public CancelOrderResult Cancel(int id)
    {
        if (!_orders.TryGetValue(id, out var order))
        {
            return NoSuchOrder(id);
        }

        if (order.Shipped)
        {
            return AlreadyShipped(id);
        }

        _orders.Remove(id);
        return order;
    }

    private static Conflict AlreadyShipped(int id) =>
        new Conflict($"Order {id} can't be changed.").WithDetail("It has already shipped.", OrderCodes.AlreadyShipped);

    private static NotFound NoSuchOrder(int id) =>
        new NotFound($"Order {id} doesn't exist.").WithCode(OrderCodes.NoSuchOrder);
}
