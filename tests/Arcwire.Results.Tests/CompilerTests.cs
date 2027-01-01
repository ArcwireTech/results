using Microsoft.CodeAnalysis;

namespace Arcwire.Results.Tests;

/// <summary>The library's main promise is what the compiler rejects, so these compile code against it.</summary>
public class CompilerTests
{
    private const string AllArms = """
        int => 0, NotFound => 1, Invalid => 2, Conflict => 3, Forbidden => 4,
        Failure => 5, RateLimited => 6, Unavailable => 7
        """;

    [Theory]
    [InlineData("int M(Result<int> r) => r switch { " + AllArms + " };")]
    [InlineData("int M(Result<int> r) => r switch { int => 0, Error => 1 };")]
    [InlineData("int M(Result r) => r switch { Success => 0, Error => 1 };")]
    [InlineData("Result M() => Result.Success;")]
    [InlineData("Result M() => new NotFound(\"x\");")]
    [InlineData("Result M(bool ok) => ok ? Result.Success : new NotFound(\"x\");")]
    [InlineData("int M(Mine r) => r switch { Order => 0, TooLate => 1 }; record TooLate() : Conflict(\"x\"); union Mine(Order, TooLate);")]
    [InlineData("int M(Mine r) => r switch { Order => 0, Conflict => 1 }; record TooLate() : Conflict(\"x\"); union Mine(Order, TooLate);")]
    [InlineData("Result<int> M() => 1;")]
    [InlineData("Result<int> M() => new NotFound(\"x\");")]
    [InlineData("Result<IEnumerable<int>> M(IEnumerable<int> values) => new(values);")]
    [InlineData("Result<IEnumerable<int>> M(IEnumerable<int> values) => values;")]
    public void Accepts(string code) => Assert.Empty(Compile(code));

    [Theory]
    [InlineData("int M(Result<int> r) => r switch { int => 0, NotFound => 1 };", "CS8509")]
    [InlineData("int M(Result<int> r) => r switch { Error => 1 };", "CS8509")]
    [InlineData("int M(Result r) => r switch { Success => 0, NotFound => 1 };", "CS8509")]
    [InlineData("Result M() => 1;", "CS0029")]
    [InlineData("NotFound M() => new NotFound(\"x\").WithDetail(\"y\");", "CS1061")]
    [InlineData("Invalid M() => new Invalid(\"field\", \"message\");", "CS1729")]
    [InlineData("int M(Result<int> r) => r;", "CS0029")]
    [InlineData("Result<int> M() => \"text\";", "CS0029")]
    [InlineData("record Mine() : Error(\"x\") { }", "CS9382")]
    [InlineData("int M(Mine r) => r switch { Order => 0 }; record TooLate() : Conflict(\"x\"); union Mine(Order, TooLate);", "CS8509")]
    public void Rejects(string code, string expected) => Assert.Contains(expected, Compile(code));

    private static IEnumerable<string> Compile(string member) =>
        TestCompilation.Create(member)
            .GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)
            .Select(diagnostic => diagnostic.Id);
}
