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
