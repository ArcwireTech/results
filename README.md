# Arcwire.Results

A small result type for .NET, built on [C# unions](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/union). It needs .NET 11 and C# 15.

The packages aren't on NuGet yet. Until they are, clone the repository and reference the projects.

```csharp
public union Result<T>(T, Error) where T : notnull;
public union Result(Success, Error);
```

A result is either a value or an error, and `Result` is for when there is no value to return. `Error` is a [closed](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/closed) record, so the compiler knows every kind of error there is and checks that a `switch` handles them all.

| Package | What it adds |
| --- | --- |
| `Arcwire.Results` | The results, the errors and the [analysers](#analysers) |
| `Arcwire.Results.AspNetCore` | [HTTP responses](#aspnet-core) |
| `Arcwire.Results.FluentValidation` | [Validation](#fluentvalidation) that returns a result |
| `Arcwire.Results.Xunit` | [Assertions](#testing-with-xunit) for your tests |

## Returning a result

Return the value or the error. Both convert to the result.

```csharp
public Result<Order> Get(int id) =>
    _orders.TryGetValue(id, out var order) ? order : new NotFound($"Order {id} doesn't exist.");
```

| Error | Use it when | Can also have |
| --- | --- | --- |
| `NotFound` | It doesn't exist | |
| `Forbidden` | The caller isn't allowed to do this | |
| `Failure` | It is expected, and nothing else fits | |
| `RateLimited` | The caller has reached a limit | A `RetryAfter` |
| `Unavailable` | A dependency failed, or its circuit breaker is open | A `RetryAfter` |
| `Invalid` | The input is wrong, whatever the current state is | Details |
| `Conflict` | The input is fine, but the current state doesn't allow it | Details |

Every error has a message. `Invalid` and `Conflict` can also say everything that is wrong, one detail at a time:

```csharp
return new NotFound("Order 9 doesn't exist.");

return new Invalid("The order isn't valid.")
    .WithDetail("quantity", "Order at least one.")
    .WithDetail("postcode", "Enter a postcode.")
    .WithDetail("We don't deliver on Sundays.");
```

With two strings, the field comes first. A third is a code for that detail. The message of an `Invalid` is optional. Errors don't change, so `WithDetail` returns a copy.

For a method with nothing to return, use `Result`:

```csharp
public Result Delete(int id) =>
    _orders.Remove(id) ? Result.Success : new NotFound($"Order {id} doesn't exist.");
```

### Your own errors

The seven errors tell the system what to do. To say what happened in your business logic, inherit from one of them:

```csharp
public sealed record AlreadyShipped(int OrderId) : Conflict($"Order {OrderId} has already shipped.")
{
    public override int EventId => 2001;
}

return new AlreadyShipped(id);
```

Anything that handles a `Conflict` handles this too, and it is still a 409. A caller that cares can handle it on its own:

```csharp
AlreadyShipped shipped => $"Order {shipped.OrderId} is on its way",
Conflict => "Not right now",
```

Every error has a `Code`, which is the name of its type. It is in the response, and in the logs if you log the error. Override it if the code has to stay the same when the type is renamed:

```csharp
public override string Code => "orders.already_shipped";
```

### Event IDs and severity

Every error has an `EventId` and a `Severity` for your logs. Neither is sent to the caller. The library doesn't log anything itself, so how and where you log them is up to the application.

| Error | `EventId` | `Severity` |
| --- | --- | --- |
| `Invalid` | 400 | Information |
| `Forbidden` | 403 | Information |
| `NotFound` | 404 | Information |
| `Conflict` | 409 | Information |
| `Failure` | 422 | Warning |
| `RateLimited` | 429 | Warning |
| `Unavailable` | 503 | Error |

Your own errors each need an ID of 1000 or more, and can override `Severity`. ARC003 reports an ID that is missing, or that another error in the same project uses. It can't see other projects, so give each service its own range.

### Handling your own errors

The compiler doesn't say when a `switch` on a `Result<T>` handles `Conflict` and not `AlreadyShipped`, because `Conflict` covers it. The caller then gets the normal handling for a conflict. You can't inherit from `Error` itself, so there are never more than seven kinds.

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

To return an error of your own, which inherits from `Invalid`, pass it in and the failures are added to it:

```csharp
return validator.Check(command, new InvalidOrder());
```

Use `CheckAsync` for validators with async rules. Only failures with a severity of `Error` count, so a rule marked as a warning doesn't fail the check. Call the validator yourself if you need those.

The codes are FluentValidation's own, such as `NotEmptyValidator`. If a client relies on one, set it with `WithErrorCode`.

## ASP.NET Core

`Arcwire.Results.AspNetCore` turns a result into a minimal API response, with errors as problem details (`Invalid` is 400, `Forbidden` 403, `NotFound` 404, `Conflict` 409, `Failure` 422, `RateLimited` 429 and `Unavailable` 503):

```csharp
app.MapGet("/orders/{id:int}", (int id, OrderService orders) => orders.Get(id).ToHttp());
```

Success is always a 200, with the value if there is one. To send something else, choose it after `ToHttp()`:

```csharp
orders.Place(command).ToHttp().Created(order => $"/orders/{order.Id}")  // 201 with its URL
orders.Queue(command).ToHttp().Accepted(job => $"/jobs/{job.Id}")       // 202 with the URL to check on it
orders.Update(command).ToHttp().NoContent()                             // 204, leaving the value out
orders.Invoice(id).ToHttp().As(pdf => TypedResults.File(pdf))           // anything else
```

These only change the response for success. An error is always sent as problem details.

`error.ToProblem()` converts a single error, for endpoints that `switch` on a result. Messages, details and codes are returned to the caller, so don't put internal information in them.

```json
{
  "title": "Conflict",
  "status": 409,
  "detail": "Order 2 has already shipped.",
  "code": "AlreadyShipped"
}
```

Other properties of your own errors, such as `OrderId`, aren't sent. If the error has details, they are in `errors`:

```json
{
  "title": "Bad Request",
  "status": 400,
  "detail": "The order isn't valid.",
  "code": "Invalid",
  "errors": [
    { "field": "quantity", "message": "Order at least one.", "code": "quantity.min" },
    { "field": "postcode", "message": "Enter a postcode." }
  ]
}
```

An endpoint can decide that an error isn't one for its caller. Shipping an order twice leaves them with what they asked for, so this returns a 200:

```csharp
app.MapPost("/orders/{id:int}/shipment", IResult (int id, OrderService orders) =>
    orders.Ship(id) switch
    {
        Success => TypedResults.Ok(new { OrderId = id }),
        AlreadyShipped shipped => TypedResults.Ok(new { shipped.OrderId }),
        Error error => error.ToProblem(),
    });
```

Field names are converted to camel case to match the JSON, so `Lines[0].Sku` becomes `lines[0].sku`.

This isn't the shape that ASP.NET Core uses for its own validation errors, so a client can't read it as `HttpValidationProblemDetails`. Use `ErrorResponse` instead. `RetryAfter` is sent as a `Retry-After` header.

OpenAPI describes all of the errors for an endpoint that returns `ToHttp()`. An endpoint that returns a plain `IResult` has to describe its own, with `ProducesProblem`.

[samples/Orders](https://github.com/ArcwireTech/results/tree/main/samples/Orders) is a working API that uses all of this.

## Testing with xUnit

`Arcwire.Results.Xunit` adds two assertions to xUnit v3's `Assert`. Each one returns what it found, so you can check it further:

```csharp
var order = Assert.Success(orders.Get(1));
Assert.Equal(2, order.Quantity);

var shipped = Assert.Error<AlreadyShipped>(orders.Cancel(2));
Assert.Equal(2, shipped.OrderId);
```

`Assert.Error<Conflict>` also accepts an `AlreadyShipped`. If an assertion fails, the message shows the value or the whole error, with its details.

`Assert.IsType<NotFound>(result)` always fails, because it sees the result and not what is inside it.

## Analysers

The compiler checks `switch` expressions. The package comes with analysers for some mistakes that it doesn't check:

| Rule | Severity | Reports |
| --- | --- | --- |
| ARC001 | Warning | A result that is ignored, so a failure would go unnoticed. Assign it to `_` if that is deliberate |
| ARC002 | Warning | A `switch` statement that misses a case |
| ARC003 | Warning | An error of your own without an event ID, or with one that another error uses |
| ARC004 | Warning | An endpoint or controller action that returns a result without `ToHttp()`, so an error would be sent as a 200 |
| ARC005 | Warning | A `WithDetail` whose copy is dropped, so it does nothing |

They cover `Result`, `Result<T>` and tasks that return one. Change a severity in `.editorconfig`, such as `dotnet_diagnostic.ARC001.severity = error`.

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

## Licence

[MIT](https://github.com/ArcwireTech/results/blob/main/LICENSE)
