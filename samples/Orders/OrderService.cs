using Arcwire.Results;
using Arcwire.Results.FluentValidation;
using FluentValidation;

namespace Orders;

public sealed class OrderService(IValidator<PlaceOrder> validator)
{
    private readonly Dictionary<int, Order> _orders = new()
    {
        [1] = new Order(1, Quantity: 2, "AB1 2CD"),
        [2] = new Order(2, Quantity: 5, "EF3 4GH", Shipped: true),
    };

    public Result<Order> Get(int id) =>
        _orders.TryGetValue(id, out var order) ? order : new NotFound($"Order {id} doesn't exist.");

    // Save only runs if the command is valid.
    public Result<Order> Place(PlaceOrder command) =>
        validator.Check(command, new InvalidOrder()).Bind(Save);

    // Nothing to return, so this is a Result with no type.
    public Result Ship(int id)
    {
        if (!Get(id).TryGet(out var order, out var error))
        {
            return error;
        }

        if (order.Shipped)
        {
            return new AlreadyShipped(id);
        }

        _orders[id] = order with { Shipped = true };
        return Result.Success;
    }

    public Result<Order> ChangeQuantity(int id, int quantity)
    {
        if (quantity < 1)
        {
            return new Invalid().WithDetail("quantity", "Order at least one.");
        }

        if (!Get(id).TryGet(out var order, out var error))
        {
            return error;
        }

        return order.Shipped
            ? new AlreadyShipped(id)
            : _orders[id] = order with { Quantity = quantity };
    }

    public Result<Order> Cancel(int id)
    {
        if (!_orders.TryGetValue(id, out var order))
        {
            return new NotFound($"Order {id} doesn't exist.");
        }

        if (order.Shipped)
        {
            return new AlreadyShipped(id);
        }

        _orders.Remove(id);
        return order;
    }

    private Result<Order> Save(PlaceOrder command)
    {
        var order = new Order(_orders.Keys.Max() + 1, command.Quantity, command.Postcode);
        _orders.Add(order.Id, order);
        return order;
    }
}
