using Arcwire.Results;

namespace Orders;

// The only two things that can go wrong when cancelling, and the compiler knows it.
public union CancelOrderResult(Order, NotFound, Conflict);
