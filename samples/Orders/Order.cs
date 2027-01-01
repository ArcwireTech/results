namespace Orders;

public sealed record Order(int Id, int Quantity, bool Shipped = false);
