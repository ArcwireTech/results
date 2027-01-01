using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Arcwire.Results.Tests;

internal static class TestCompilation
{
    public static CSharpCompilation Create(string member)
    {
        var source = $$"""
            #nullable enable
            using System;
            using System.Collections.Generic;
            using System.Threading.Tasks;
            using Arcwire.Results;
            using Arcwire.Results.AspNetCore;
            using Microsoft.AspNetCore.Builder;
            using Microsoft.AspNetCore.Http;
            using Microsoft.AspNetCore.Mvc;

            public record Order(int Id, bool Shipped);
            public union CancelOrderResult(Order, NotFound, Conflict);
            public union Shape(int, string);

            class C { {{member}} }
            """;
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => MetadataReference.CreateFromFile(path));

        return CSharpCompilation.Create(
            "Test",
            [CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest))],
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }
}
