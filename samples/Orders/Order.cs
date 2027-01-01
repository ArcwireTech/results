namespace Orders;

public sealed record Order(int Id, int Quantity, string Postcode, bool Shipped = false);
