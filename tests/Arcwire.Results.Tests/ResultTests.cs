namespace Arcwire.Results.Tests;

public class ResultTests
{
    private static readonly NotFound Missing = new("missing");

    // Compiling is part of the test: warnings are errors, so a switch that misses a case fails the build.
    private static string Describe(Result<int> result) => result switch
    {
        int value => $"value {value}",
        NotFound => "not found",
        Invalid => "invalid",
        Conflict => "conflict",
        Forbidden => "forbidden",
        Failure => "failure",
        RateLimited => "rate limited",
        Unavailable => "unavailable",
    };

    [Fact]
    public void Holds_a_value_or_an_error()
    {
        Assert.Equal("value 42", Describe(42));
        Assert.Equal("not found", Describe(Missing));
    }

    [Fact]
    public void Map_changes_a_value_and_passes_an_error_on()
    {
        Assert.Equal("value 2", Describe(((Result<string>)"ab").Map(text => text.Length)));
        Assert.Same(Missing, ((Result<string>)Missing).Map(text => text.Length).Value);
    }

    [Fact]
    public void Bind_runs_the_next_step_only_after_a_value()
    {
        var calls = 0;
        Result<int> Next(string text)
        {
            calls++;
            return new Conflict(text);
        }

        Assert.Equal("conflict", Describe(((Result<string>)"ab").Bind(Next)));
        Assert.Same(Missing, ((Result<string>)Missing).Bind(Next).Value);
        Assert.Equal(1, calls);
    }

    [Fact]
    public async Task Async_steps_chain_and_stop_at_the_first_error()
    {
        static Task<Result<int>> Start(Result<int> result) => Task.FromResult(result);
        static Task<Result<int>> Double(int value) => Task.FromResult<Result<int>>(value * 2);

        Assert.Equal("value 9", Describe(await Start(4).BindAsync(Double).MapAsync(value => value + 1)));
        Assert.Same(Missing, (await Start(Missing).BindAsync(Double).MapAsync(value => value + 1)).Value);
    }

    [Fact]
    public async Task A_result_without_a_value_holds_success_or_an_error()
    {
        Result failed = Missing;

        Assert.False(Result.Success.TryGetError(out var noError));
        Assert.Null(noError);
        Assert.True(failed.TryGetError(out var error));
        Assert.Same(Missing, error);
        Assert.Throws<InvalidOperationException>(() => default(Result).TryGetError(out _));
        await Assert.ThrowsAsync<InvalidOperationException>(() => default(Result).BindAsync(() => Task.FromResult(Result.Success)));
    }

    [Fact]
    public async Task Steps_with_and_without_a_value_chain_together()
    {
        static Result Save(int value) => value > 0 ? Result.Success : Missing;
        static Result<int> Count() => 7;
        static Task<Result> SaveAsync(int value) => Task.FromResult(Save(value));
        static Task<Result> AgainAsync() => Task.FromResult(Result.Success);
        static Task<Result<int>> CountAsync() => Task.FromResult(Count());

        Assert.Equal("value 7", Describe(((Result<int>)1).Bind(Save).Bind(() => Result.Success).Bind(Count)));
        Assert.Equal("not found", Describe(((Result<int>)0).Bind(Save).Bind(() => Result.Success).Bind(Count)));
        Assert.Equal("value 7", Describe(await CountAsync().BindAsync(SaveAsync).BindAsync(AgainAsync).BindAsync(CountAsync)));
        Assert.Equal("not found", Describe(await SaveAsync(0).BindAsync(AgainAsync).BindAsync(CountAsync)));
    }

    [Fact]
    public void TryGet_returns_one_side()
    {
        Assert.True(((Result<int>)42).TryGet(out var value, out var noError));
        Assert.Equal(42, value);
        Assert.Null(noError);

        Assert.False(((Result<int>)Missing).TryGet(out _, out var error));
        Assert.Same(Missing, error);
    }

    [Fact]
    public void An_error_is_never_taken_for_the_value()
    {
        Result<object> result = Missing;

        Assert.False(result.TryGet(out _, out _));
        Assert.Same(Missing, result.Map(value => value.ToString()!).Value);
    }

    [Fact]
    public async Task An_empty_result_says_so()
    {
        Result<int> empty = default;

        Assert.Throws<InvalidOperationException>(() => empty.TryGet(out _, out _));
        Assert.Throws<InvalidOperationException>(() => empty.Map(value => value));
        Assert.Throws<InvalidOperationException>(() => empty.Bind<int>(value => value));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => empty.BindAsync(value => Task.FromResult<Result<int>>(value)));
    }

    [Fact]
    public async Task Exceptions_are_not_caught()
    {
        Result<int> result = 1;

        Assert.Throws<TimeoutException>(() => result.Map<int>(_ => throw new TimeoutException()));
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => result.BindAsync<int>(_ => throw new OperationCanceledException()));
    }
}
