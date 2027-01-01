using Arcwire.Results.Analyzers;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Arcwire.Results.Tests;

public class AnalyzerTests
{
    private const string AllErrors =
        "case NotFound: case Invalid: case Conflict: case Forbidden: case Failure: case RateLimited: case Unavailable: break;";

    [Theory]
    [InlineData("void M(Func<Result<int>> f) { f(); }")]
    [InlineData("void M(Func<Result> f) { f(); }")]
    [InlineData("void M(Func<CancelOrderResult> f) { f(); }")]
    [InlineData("async Task M(Func<Task<Result<int>>> f) { await f(); }")]
    [InlineData("async Task M(Func<Task<Result<int>>> f) { await f().ConfigureAwait(false); }")]
    [InlineData("void M(Func<Task<Result<int>>> f) { f(); }")]
    [InlineData("void M(C? c) { c?.Get(); } Result<int> Get() => 1;")]
    [InlineData("Action M(Func<Result<int>> f) => () => f();")]
    public Task Reports_an_ignored_result(string code) => Expect(code, "ARC001");

    [Theory]
    [InlineData("void M(Func<Result<int>> f) { _ = f(); }")]
    [InlineData("void M(Func<Result<int>> f) { var r = f(); r = f(); }")]
    [InlineData("Func<Result<int>> M(Func<Result<int>> f) => () => f();")]
    [InlineData("void M(Func<int> f) { f(); }")]
    [InlineData("void M(Func<Shape> f) { f(); }")]
    public Task Allows_a_result_that_is_used_or_discarded(string code) => Expect(code);

    [Theory]
    [InlineData("void M(Result<Order> r) { switch (r) { case Order: break; case NotFound: break; } }")]
    [InlineData("void M(Result<Order> r) { switch (r) { case Error: break; } }")]
    [InlineData("void M(Result r) { switch (r) { case Success: break; } }")]
    [InlineData("void M(Result<Order> r) { switch (r) { case Order { Shipped: true }: break; case Error: break; } }")]
    [InlineData("void M(Result<Order> r) { switch (r) { case Order o when o.Shipped: break; case Error: break; } }")]
    [InlineData("void M(CancelOrderResult r) { switch (r) { case Order: break; case NotFound: break; } }")]
    public Task Reports_a_switch_statement_that_misses_a_case(string code) => Expect(code, "ARC002");

    [Theory]
    [InlineData("void M(Result<Order> r) { switch (r) { case Order: break; " + AllErrors + " } }")]
    [InlineData("void M(Result<Order> r) { switch (r) { case Order o: break; case Error e: break; } }")]
    [InlineData("void M(Result<Order> r) { switch (r) { case Order or Error: break; } }")]
    [InlineData("void M(Result<Order> r) { switch (r) { case Order { }: break; case Error: break; } }")]
    [InlineData("void M(Result<Order> r) { switch (r) { case Order: break; default: break; } }")]
    [InlineData("void M(Result<Order> r) { switch (r) { case Order: break; case var other: break; } }")]
    [InlineData("void M(CancelOrderResult r) { switch (r) { case Order: break; case NotFound or Conflict: break; } }")]
    [InlineData("void M(Shape s) { switch (s) { case int: break; } }")]
    public Task Allows_a_complete_switch_statement(string code) => Expect(code);

    [Theory]
    [InlineData("object? M(Result<int> r) => r.Value;", "ARC003")]
    [InlineData("object? M(CancelOrderResult r) => r.Value;", "ARC003")]
    [InlineData("object? M(Shape s) => s.Value;")]
    [InlineData("bool M(Result<int> r) => r is NotFound && r.TryGet(out _, out _);")]
    public Task Suggests_an_alternative_to_the_untyped_value(string code, params string[] expected) => Expect(code, expected);

    [Theory]
    [InlineData("void M(WebApplication app, Func<Result<int>> f) { app.MapGet(\"/\", () => f()); }")]
    [InlineData("void M(WebApplication app, Func<Result> f) { app.MapPost(\"/\", f); }")]
    [InlineData("void M(WebApplication app, Func<Task<Result<int>>> f) { app.MapGet(\"/\", async () => await f()); }")]
    [InlineData("void M(WebApplication app) { app.MapGroup(\"/x\").MapDelete(\"/\", Get); } static Result<int> Get() => 1;")]
    [InlineData("void M(WebApplication app, Func<CancelOrderResult> f) { app.MapPut(\"/\", (int id) => f()); }")]
    [InlineData("public class Orders : ControllerBase { public Result<int> Get() => 1; }")]
    [InlineData("public class Orders : ControllerBase { public async Task<Result> Get() { await Task.Yield(); return Result.Success; } }")]
    public Task Reports_an_endpoint_that_returns_a_result(string code) => Expect(code, "ARC004");

    [Theory]
    [InlineData("void M(WebApplication app, Func<Result<int>> f) { app.MapGet(\"/\", () => f().ToHttp()); }")]
    [InlineData("void M(WebApplication app, Func<Result> f) { app.MapPost(\"/\", () => f().ToHttp().Accepted()); }")]
    [InlineData("void M(WebApplication app) { app.MapGet(\"/\", () => 1); }")]
    [InlineData("public class Orders : ControllerBase { public IResult Get() => ((Result<int>)1).ToHttp(); }")]
    [InlineData("public class Orders : ControllerBase { [NonAction] public Result<int> Get() => 1; private Result Other() => Result.Success; }")]
    [InlineData("public class Orders { public Result<int> Get() => 1; }")]
    public Task Allows_an_endpoint_that_converts_its_result(string code) => Expect(code);

    [Theory]
    [InlineData("void M(Invalid error) { error.WithDetail(\"x\"); }", "ARC005")]
    [InlineData("void M(NotFound error, ErrorCode<Error> code) { error.WithCode(code); }", "ARC005")]
    [InlineData("void M(Invalid error) { error = error.WithDetail(\"x\"); }")]
    [InlineData("void M(Invalid error) { _ = error.WithDetail(\"x\"); }")]
    [InlineData("Error M(Invalid error) => error.WithDetail(\"x\");")]
    public Task Reports_a_changed_error_that_is_dropped(string code, params string[] expected) => Expect(code, expected);

    [Fact]
    public async Task The_message_names_what_is_missing()
    {
        var diagnostics = await Analyze("void M(CancelOrderResult r) { switch (r) { case Order: break; } }");

        Assert.Equal("The switch statement doesn't handle 'NotFound', 'Conflict'", Assert.Single(diagnostics).GetMessage());
    }

    private static async Task Expect(string code, params string[] expected) =>
        Assert.Equal(expected, (await Analyze(code)).Select(diagnostic => diagnostic.Id));

    private static async Task<IEnumerable<Diagnostic>> Analyze(string code)
    {
        var compilation = TestCompilation.Create(code);
        Assert.DoesNotContain(compilation.GetDiagnostics(), d => d.Severity == DiagnosticSeverity.Error);

        return await compilation
            .WithAnalyzers([new IgnoredResultAnalyzer(), new IncompleteSwitchAnalyzer(), new UntypedValueAnalyzer(), new UnconvertedEndpointAnalyzer(), new DroppedErrorAnalyzer()])
            .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken);
    }
}
