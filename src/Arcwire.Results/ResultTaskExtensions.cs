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
}
