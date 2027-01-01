using System.Diagnostics.CodeAnalysis;

namespace Arcwire.Results;

/// <summary>
/// Either success with nothing to return, or an <see cref="Error"/>. Use <see cref="Result{T}"/> to return a value.
/// </summary>
/// <remarks>
/// This is a struct, so <c>default</c> holds neither. The members below throw
/// <see cref="InvalidOperationException"/> if they are given one.
/// </remarks>
public union Result(Success, Error)
{
    /// <summary>A successful result.</summary>
    public static Result Success { get; } = new(new Success());

    /// <summary>Gets the error if there is one, for returning early.</summary>
    /// <returns><see langword="true"/> if the result holds an error.</returns>
    public bool TryGetError([NotNullWhen(true)] out Error? error)
    {
        error = this switch
        {
            Error e => e,
            Results.Success => null,
            null => throw Empty(),
        };

        return error is not null;
    }

    /// <summary>Runs the next step, which can fail too, or passes the error on.</summary>
    public Result Bind(Func<Result> next) => TryGetError(out var error) ? error : next();

    /// <inheritdoc cref="Bind(Func{Result})"/>
    public Result<TOut> Bind<TOut>(Func<Result<TOut>> next) where TOut : notnull =>
        TryGetError(out var error) ? error : next();

    /// <inheritdoc cref="Bind(Func{Result})"/>
    public async Task<Result> BindAsync(Func<Task<Result>> next) =>
        TryGetError(out var error) ? error : await next().ConfigureAwait(false);

    /// <inheritdoc cref="Bind(Func{Result})"/>
    public async Task<Result<TOut>> BindAsync<TOut>(Func<Task<Result<TOut>>> next) where TOut : notnull =>
        TryGetError(out var error) ? error : await next().ConfigureAwait(false);

    private static InvalidOperationException Empty() =>
        new("This Result is empty. It was never given a success or an error.");
}

/// <summary>
/// Either a value or an <see cref="Error"/>, never both. Use <see cref="Result"/> if there is no value to return.
/// </summary>
/// <remarks>
/// This is a struct, so <c>default</c> holds neither. The members below throw
/// <see cref="InvalidOperationException"/> if they are given one. They check for an error before a
/// value, because an error is also an <see cref="object"/> in a <c>Result&lt;object&gt;</c>.
/// </remarks>
public union Result<T>(T, Error) where T : notnull
{
    /// <summary>Gets the value or the error, for returning early.</summary>
    /// <returns><see langword="true"/> if the result holds a value.</returns>
    public bool TryGet([NotNullWhen(true)] out T? value, [NotNullWhen(false)] out Error? error)
    {
        (value, error) = this switch
        {
            Error e => (default(T?), e),
            T v => (v, (Error?)null),
            null => throw Empty(),
        };

        return error is null;
    }

    /// <summary>Changes the value, or passes the error on.</summary>
    public Result<TOut> Map<TOut>(Func<T, TOut> map) where TOut : notnull => this switch
    {
        Error error => error,
        T value => map(value),
        null => throw Empty(),
    };

    /// <summary>Runs the next step, which can fail too, or passes the error on.</summary>
    public Result<TOut> Bind<TOut>(Func<T, Result<TOut>> next) where TOut : notnull => this switch
    {
        Error error => error,
        T value => next(value),
        null => throw Empty(),
    };

    /// <inheritdoc cref="Bind{TOut}"/>
    public async Task<Result<TOut>> BindAsync<TOut>(Func<T, Task<Result<TOut>>> next) where TOut : notnull => this switch
    {
        Error error => error,
        T value => await next(value).ConfigureAwait(false),
        null => throw Empty(),
    };

    /// <inheritdoc cref="Bind{TOut}"/>
    public Result Bind(Func<T, Result> next) =>
        TryGet(out var value, out var error) ? next(value) : error;

    /// <inheritdoc cref="Bind{TOut}"/>
    public async Task<Result> BindAsync(Func<T, Task<Result>> next) =>
        TryGet(out var value, out var error) ? await next(value).ConfigureAwait(false) : error;

    private static InvalidOperationException Empty() =>
        new($"This Result<{typeof(T).Name}> is empty. It was never given a value or an error.");
}
