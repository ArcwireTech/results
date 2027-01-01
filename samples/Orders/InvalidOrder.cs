using Arcwire.Results;

namespace Orders;

// Inherits from Invalid, so it is a 400. The validator adds what is wrong as details.
public sealed record InvalidOrder() : Invalid("The order isn't valid.")
{
    public override int EventId => 2002;
}
