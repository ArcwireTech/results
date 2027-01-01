using Arcwire.Results;

namespace Orders;

// Still a conflict to anything that handles conflicts, and a type of its own to anything that needs to know more.
public sealed record AlreadyShipped(int OrderId) : Conflict($"Order {OrderId} has already shipped.")
{
    public override int EventId => 2001;
}
