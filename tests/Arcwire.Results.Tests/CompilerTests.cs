using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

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
    [InlineData("Result<int> M() => 1;")]
    [InlineData("Result<int> M() => new NotFound(\"x\");")]
    [InlineData("Result<IEnumerable<int>> M(IEnumerable<int> values) => new(values);")]
    [InlineData("Result<IEnumerable<int>> M(IEnumerable<int> values) => values;")]
    public void Accepts(string code) => Assert.Empty(Compile(code));

    [Theory]
    [InlineData("int M(Result<int> r) => r switch { int => 0, NotFound => 1 };", "CS8509")]
    [InlineData("int M(Result<int> r) => r switch { Error => 1 };", "CS8509")]
    [InlineData("int M(Result<int> r) => r;", "CS0029")]
    [InlineData("Result<int> M() => \"text\";", "CS0029")]
    [InlineData("record Mine() : Error(\"x\") { }", "CS9382")]
    public void Rejects(string code, string expected) => Assert.Contains(expected, Compile(code));

    private static string[] Compile(string member)
    {
        var source = $$"""
            #nullable enable
            using System.Collections.Generic;
            using Arcwire.Results;
            class C { {{member}} }
            """;
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));

        return
        [
            .. CSharpCompilation
                .Create(
                    "Test",
                    [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest))],
                    references,
                    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
                .GetDiagnostics(TestContext.Current.CancellationToken)
                .Where(diagnostic => diagnostic.Severity >= DiagnosticSeverity.Warning)
                .Select(diagnostic => diagnostic.Id),
        ];
    }
}
