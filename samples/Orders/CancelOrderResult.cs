using Arcwire.Results;

namespace Orders;

// The only two things that can go wrong when cancelling, and the compiler makes callers handle both.
public union CancelOrderResult(Order, NotFound, AlreadyShipped);
