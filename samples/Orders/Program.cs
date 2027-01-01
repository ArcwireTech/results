using Arcwire.Results;
using Arcwire.Results.AspNetCore;
using Orders;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<OrderService>();
builder.Services.AddOpenApi();

var app = builder.Build();

app.MapOpenApi();

app.MapGet("/orders/{id:int}", (int id, OrderService orders) =>
    orders.Get(id).ToHttpResult());

app.MapPut("/orders/{id:int}/quantity/{quantity:int}", (int id, int quantity, OrderService orders) =>
    orders.ChangeQuantity(id, quantity).ToHttpResult());

app.MapDelete("/orders/{id:int}", IResult (int id, OrderService orders) =>
    orders.Cancel(id) switch
    {
        Order => TypedResults.NoContent(),
        NotFound notFound => notFound.ToProblem(),
        Conflict conflict => conflict.ToProblem(),
    });

app.Run();
