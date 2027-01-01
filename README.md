# Arcwire.Results

A small result type for .NET, built on [C# unions](https://learn.microsoft.com/dotnet/csharp/language-reference/builtin-types/union). It needs .NET 11 and C# 15.

```csharp
public union Result<T>(T, Error) where T : notnull;
```

A result is either a value or an error. `Error` is a [closed](https://learn.microsoft.com/dotnet/csharp/language-reference/keywords/closed) record, so the compiler knows every error there is and checks that a `switch` handles them all.

## Returning a result

Return the value or the error. Both convert to the result.

```csharp
public Result<Order> Get(int id) =>
    _orders.TryGetValue(id, out var order) ? order : new NotFound($"Order {id} doesn't exist.");
```

| Error | Use it when | HTTP status |
| --- | --- | --- |
| `Invalid` | The input failed validation | 400 |
| `Unauthorized` | The caller hasn't been authenticated | 401 |
| `Forbidden` | The caller isn't allowed to do this | 403 |
| `NotFound` | It doesn't exist | 404 |
| `Conflict` | The current state doesn't allow it | 409 |
| `Failure` | It is expected, and nothing else fits | 422 |
| `Unavailable` | A dependency is down, so try again later | 503 |

For a method with nothing to return, use `Result<Success>` and `return new Success();`.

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

// Chain steps, stopping at the first error
return Get(id).Map(order => order.Quantity);
```

`Map` changes the value and `Bind` runs another step that can fail. `MapAsync` and `BindAsync` do the same for async steps.

## When only some errors are possible

Declare a union of exactly those. The error records work in any union.

```csharp
public union CancelOrderResult(Order, NotFound, Conflict);
```

## ASP.NET Core

`Arcwire.Results.AspNetCore` turns a result into a minimal API response, with errors as problem details:

```csharp
app.MapGet("/orders/{id:int}", (int id, OrderService orders) => orders.Get(id).ToHttpResult());
```

`error.ToProblem()` converts a single error, for endpoints that switch on their own union. An error's message is returned to the caller, so don't put internal details in it.

[samples/Orders](samples/Orders) is a working API that uses all of this.

## Things to know

- **Exhaustiveness is a warning.** Add `<WarningsAsErrors>CS8509</WarningsAsErrors>` to your project to make a missing case fail the build.
- **Avoid `_` arms.** They accept any case, so the compiler can't tell you about a new one. Use `Error` to group the rest.
- **`default(Result<T>)` is empty.** A union is a struct. The members here throw `InvalidOperationException` for an empty result, and a `switch` without a `null` arm throws `SwitchExpressionException`.
- **Don't send a `Result<T>` as JSON.** The value and the error are both written as plain objects, so it can't be read back. Convert it to a response at the edge.
- **Value types are boxed**, because a union holds its contents as an `object`.

## Moving from Ardalis.Result

| Ardalis.Result | Arcwire.Results |
| --- | --- |
| `Result<T>.Success(value)` | `value` |
| `Result.Success()` | `new Success()` |
| `Result<T>.NotFound("…")`, and the same for `Conflict`, `Unauthorized`, `Forbidden` and `Unavailable` | `new NotFound("…")` and so on |
| `Result<T>.Invalid(new ValidationError(id, message))` | `new Invalid(field, message)` |
| `Result<T>.Error("…")` | `new Failure("…")` |
| `result.Status` and `result.IsSuccess` | `switch`, or `TryGet` |
| `result.Value` | the value from the `switch` or `TryGet`. Don't use `.Value`, which is the untyped contents of the union |
| `ToMinimalApiResult()` | `ToHttpResult()` |

There is no equivalent of `CriticalError` (throw an exception), `Created` and `NoContent` (choose those in the endpoint), paged results, MVC filters or the FluentValidation package.

## Building

```bash
dotnet test --solution Results.slnx
```
