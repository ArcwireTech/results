# Arcwire.Results

A small result type for .NET, built on [C# unions](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/union). It needs .NET 11 and C# 15.

```csharp
public union Result<T>(T, Error) where T : notnull;
public union Result(Success, Error);
```

A result is either a value or an error, and `Result` is for when there is no value to return. `Error` is a [closed](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/closed) record, so the compiler knows every error there is and checks that a `switch` handles them all.

## Returning a result

Return the value or the error. Both convert to the result.

```csharp
public Result<Order> Get(int id) =>
    _orders.TryGetValue(id, out var order) ? order : new NotFound($"Order {id} doesn't exist.");
```

| Error | Use it when | Can have |
| --- | --- | --- |
| `NotFound` | It doesn't exist | A code |
| `Forbidden` | The caller isn't allowed to do this | A code |
| `Failure` | It is expected, and nothing else fits | A code |
| `RateLimited` | The caller has reached a limit | A code and a `RetryAfter` |
| `Unavailable` | A dependency failed, or its circuit breaker is open | A code and a `RetryAfter` |
| `Invalid` | The input is wrong, whatever the current state is | Details, each with a field and a code |
| `Conflict` | The input is fine, but the current state doesn't allow it | Details, each with a field and a code |

Every error has a message. `Invalid` and `Conflict` can also say everything that is wrong, one detail at a time:

```csharp
return new NotFound("Order 9 doesn't exist.");

return new Invalid("The order isn't valid.")
    .WithDetail("quantity", "Order at least one.")
    .WithDetail("postcode", "Enter a postcode.")
    .WithDetail("We don't deliver on Sundays.");
```

With two strings, the field comes first. The message of an `Invalid` is optional. Errors don't change, so `WithDetail` returns a copy.

For a method with nothing to return, use `Result`:

```csharp
public Result Delete(int id) =>
    _orders.Remove(id) ? Result.Success : new NotFound($"Order {id} doesn't exist.");
```

### Error codes

The seven errors are fixed, so a `switch` can always handle them all. To be more specific, add a code from your own catalogue. A code has a value for programs and a title for people, and says which error it fits:

```csharp
public static class OrderCodes
{
    public static readonly ErrorCode<Conflict> AlreadyShipped =
        new("orders.already_shipped", "The order has already shipped");

    public static readonly ErrorCode<Invalid> QuantityTooLow =
        new("orders.quantity_too_low", "The quantity is too low");

    public static readonly ErrorCode<NotFound> NoSuchOrder =
        new("orders.no_such_order", "The order doesn't exist");
}

return new Conflict($"Order {id} can't be changed.")
    .WithDetail("It has already shipped.", OrderCodes.AlreadyShipped);
```

The compiler rejects `OrderCodes.QuantityTooLow` there, because it only fits an `Invalid`. An `ErrorCode<Error>` fits any error. The few codes that fit several need a record that implements `IErrorCode<T>` for each one.

On an error without details, the code goes on the error itself:

```csharp
return new NotFound($"Order {id} doesn't exist.").WithCode(OrderCodes.NoSuchOrder);
```

A caller that cares can check for a code, and everyone else still handles a `Conflict`:

```csharp
Conflict conflict when conflict.HasCode(OrderCodes.AlreadyShipped) => "Too late to change",
Conflict => "Not right now",
```

The compiler doesn't check that codes are handled. If a caller must handle something, make it a case in [your own union](#when-only-some-errors-are-possible).

## Using a result

```csharp
// Handle each case
var message = result switch
{
    Order order => $"Order {order.Id}",
    NotFound => "No such order",
    Error error => error.Message,
};

// Return early
if (!Get(id).TryGet(out var order, out var error))
{
    return error;
}

// Return early from a Result, which has no value
if (Delete(id).TryGetError(out var problem))
{
    return problem;
}

// Chain steps, stopping at the first error
return Get(id).Map(order => order.Quantity);
```

`Map` changes the value and `Bind` runs another step that can fail. `MapAsync` and `BindAsync` do the same for async steps.

## When only some errors are possible

Declare a union of exactly those. The error records work in any union.

```csharp
public union CancelOrderResult(Order, NotFound, Conflict);
```

## Warnings and exceptions

There is no success with warnings. If the business logic has something to say when it works, that is part of the value, so put it in `T`:

```csharp
public sealed record PlacedOrder(Order Order, bool LowStock);
```

Exceptions aren't caught. They are for things that shouldn't happen, so let them reach the application's exception handler. When a library throws for something you do expect, catch that exception, log it and return the matching error:

```csharp
catch (DbUpdateConcurrencyException ex)
{
    logger.LogWarning(ex, "Order {Id} changed during update", order.Id);
    return new Conflict("Someone else has changed this order.");
}
```

A dependency failing works the same way. With [Polly](https://www.pollydocs.org/), an open circuit breaker throws, and can say how long it will stay open:

```csharp
catch (BrokenCircuitException ex)
{
    logger.LogWarning(ex, "Payments circuit is open");
    return new Unavailable("Payments aren't available right now.", ex.RetryAfter);
}
```

## FluentValidation

`Arcwire.Results.FluentValidation` runs a validator and returns the input, or one `Invalid` with every failure:

```csharp
public Result<Order> Place(PlaceOrder command) => validator.Check(command).Bind(Save);
```

Use `CheckAsync` for validators with async rules. Only failures with a severity of `Error` count, so a rule marked as a warning doesn't fail the check. Call the validator yourself if you need those.

The codes are FluentValidation's own, such as `NotEmptyValidator`. If a client relies on one, set it with `WithErrorCode`, which also takes a code from your catalogue if it fits an `Invalid`. That uses the rule's custom state.

## ASP.NET Core

`Arcwire.Results.AspNetCore` turns a result into a minimal API response, with errors as problem details (`Invalid` is 400, `Forbidden` 403, `NotFound` 404, `Conflict` 409, `Failure` 422, `RateLimited` 429 and `Unavailable` 503):

```csharp
app.MapGet("/orders/{id:int}", (int id, OrderService orders) => orders.Get(id).ToHttp());
```

Success is always a 200, with the value if there is one. To send something else, choose it after `ToHttp()`:

```csharp
orders.Place(command).ToHttp().Created(order => $"/orders/{order.Id}")  // 201 with its URL
orders.Queue(command).ToHttp().Accepted()                               // 202, not finished yet
orders.Update(command).ToHttp().NoContent()                             // 204, leaving the value out
orders.Invoice(id).ToHttp().As(pdf => TypedResults.File(pdf))           // anything else
```

These only change the response for success. An error is always sent as problem details.

`error.ToProblem()` converts a single error, for endpoints that switch on their own union. Messages, details and codes are returned to the caller, so don't put internal information in them.

An error with details lists them in `errors`:

```json
{
  "title": "Conflict",
  "status": 409,
  "detail": "We can't place this order.",
  "errors": [
    { "field": "quantity", "message": "Only 3 left.", "code": "orders.out_of_stock", "title": "Out of stock" },
    { "field": "postcode", "message": "We don't deliver there." }
  ]
}
```

Any other error has its code at the top, and uses the code's title:

```json
{
  "title": "The order doesn't exist",
  "status": 404,
  "detail": "Order 9 doesn't exist.",
  "code": "orders.no_such_order"
}
```

Field names are converted to camel case to match the JSON, so `Lines[0].Sku` becomes `lines[0].sku`.

This isn't the shape that ASP.NET Core uses for its own validation errors, so a client can't read it as `HttpValidationProblemDetails`. Use `ErrorResponse` instead. `RetryAfter` is sent as a `Retry-After` header.

OpenAPI describes all of the errors for an endpoint that returns `ToHttp()`. An endpoint that returns a plain `IResult` has to describe its own, with `ProducesProblem`.

[samples/Orders](samples/Orders) is a working API that uses all of this.

## Analysers

The compiler checks `switch` expressions. The package comes with analysers for some mistakes that it doesn't check:

| Rule | Severity | Reports |
| --- | --- | --- |
| ARC001 | Warning | A result that is ignored, so a failure would go unnoticed. Assign it to `_` if that is deliberate |
| ARC002 | Warning | A `switch` statement that misses a case |
| ARC003 | Suggestion | Reading `.Value`, which is untyped and may be an error |
| ARC004 | Warning | An endpoint or controller action that returns a result without `ToHttp()`, so an error would be sent as a 200 |
| ARC005 | Warning | A `WithDetail` or `WithCode` whose copy is dropped, so it does nothing |

They cover `Result`, `Result<T>`, tasks that return one, and your own unions if one of the cases is an `Error`. Change a severity in `.editorconfig`, such as `dotnet_diagnostic.ARC001.severity = error`.

## Things to know

- **Exhaustiveness is a warning.** Add `<WarningsAsErrors>CS8509</WarningsAsErrors>` to your project to make a missing case fail the build.
- **Avoid `_` arms.** They accept any case, so the compiler can't tell you about a new one. Use `Error` to group the rest.
- **`default(Result<T>)` is empty.** A union is a struct. The members here throw `InvalidOperationException` for an empty result, and a `switch` without a `null` arm throws `SwitchExpressionException`.
- **Don't send a `Result<T>` as JSON.** The value and the error are both written as plain objects, so it can't be read back. Convert it to a response at the edge.
- **`NotFound` and `Conflict` are also ASP.NET Core type names.** A file that imports `Microsoft.AspNetCore.Http.HttpResults` needs an alias for one of them.
- **Value types are boxed**, because a union holds its contents as an `object`.

## Moving from Ardalis.Result

| Ardalis.Result | Arcwire.Results |
| --- | --- |
| `Result<T>.Success(value)` | `value` |
| `Result.Success()` | `Result.Success` |
| `Result<T>.NotFound("…")`, and the same for `Conflict`, `Forbidden` and `Unavailable` | `new NotFound("…")` and so on |
| `Result<T>.Invalid(new ValidationError(id, message))` | `new Invalid().WithDetail(id, message)` |
| `Result<T>.Error("…")` | `new Failure("…")` |
| `result.Status` and `result.IsSuccess` | `switch`, or `TryGet` |
| `result.Value` | the value from the `switch` or `TryGet`. Don't use `.Value`, which is the untyped contents of the union |
| `ToMinimalApiResult()` and `ToActionResult()` | `ToHttp()`. A controller action returns `IResult` |
| `Result<T>.Created(value, location)` | `value`, then `.ToHttp().Created(…)` in the endpoint |
| `Result.NoContent()` | `Result.Success`, then `.ToHttp().NoContent()` in the endpoint |

There is no equivalent of:

- **`CriticalError`:** throw an exception.
- **`Unauthorized`:** authentication happens before the service is called.
- **Success messages and validation severity:** see [warnings](#warnings-and-exceptions).
- **Correlation IDs, paged results and the MVC filters.** ARC004 reports an action that isn't converted.

## Building

```bash
dotnet test --solution Results.slnx
```
