using Arcwire.Results;
using Arcwire.Results.AspNetCore;
using FluentValidation;
using Orders;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<IValidator<PlaceOrder>, PlaceOrderValidator>();
builder.Services.AddSingleton<OrderService>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapOpenApi();

app.MapGet("/orders/{id:int}", (int id, OrderService orders) =>
    orders.Get(id).ToHttp());

app.MapPut("/orders/{id:int}/quantity/{quantity:int}", (int id, int quantity, OrderService orders) =>
    orders.ChangeQuantity(id, quantity).ToHttp());

app.MapPost("/orders", (PlaceOrder command, OrderService orders) =>
    orders.Place(command).ToHttp().Created(order => $"/orders/{order.Id}"));

// Shipping an order twice leaves the caller with what they asked for, so it isn't an error here.
app.MapPost("/orders/{id:int}/shipment", IResult (int id, OrderService orders) =>
    orders.Ship(id) switch
    {
        Success => TypedResults.Ok(new { OrderId = id }),
        AlreadyShipped shipped => TypedResults.Ok(new { shipped.OrderId }),
        Error error => error.ToProblem(),
    });

app.MapDelete("/orders/{id:int}", (int id, OrderService orders) =>
    orders.Cancel(id).ToHttp().NoContent());

app.Run();
