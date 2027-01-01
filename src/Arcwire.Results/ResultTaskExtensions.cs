namespace Arcwire.Results;

/// <summary>The same operations for a result that is still being awaited, so steps can be chained.</summary>
public static class ResultTaskExtensions
{
    /// <inheritdoc cref="Result{T}.Map{TOut}"/>
    public static async Task<Result<TOut>> MapAsync<T, TOut>(this Task<Result<T>> task, Func<T, TOut> map)
        where T : notnull
        where TOut : notnull =>
        (await task.ConfigureAwait(false)).Map(map);

    /// <inheritdoc cref="Result{T}.Bind{TOut}"/>
    public static async Task<Result<TOut>> BindAsync<T, TOut>(this Task<Result<T>> task, Func<T, Task<Result<TOut>>> next)
        where T : notnull
        where TOut : notnull =>
        await (await task.ConfigureAwait(false)).BindAsync(next).ConfigureAwait(false);

    /// <inheritdoc cref="Result{T}.Bind{TOut}"/>
    public static async Task<Result> BindAsync<T>(this Task<Result<T>> task, Func<T, Task<Result>> next)
        where T : notnull =>
        await (await task.ConfigureAwait(false)).BindAsync(next).ConfigureAwait(false);

    /// <inheritdoc cref="Result.Bind(Func{Result})"/>
    public static async Task<Result> BindAsync(this Task<Result> task, Func<Task<Result>> next) =>
        await (await task.ConfigureAwait(false)).BindAsync(next).ConfigureAwait(false);

    /// <inheritdoc cref="Result.Bind(Func{Result})"/>
    public static async Task<Result<TOut>> BindAsync<TOut>(this Task<Result> task, Func<Task<Result<TOut>>> next)
        where TOut : notnull =>
        await (await task.ConfigureAwait(false)).BindAsync(next).ConfigureAwait(false);
}
