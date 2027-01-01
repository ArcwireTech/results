using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Arcwire.Results.Analyzers;

/// <summary>Recognises results: any union that has an <c>Error</c>, or one of the errors, as a case.</summary>
internal sealed class ResultTypes
{
    private readonly INamedTypeSymbol _error;
    private readonly INamedTypeSymbol _union;
    private readonly ImmutableArray<INamedTypeSymbol> _tasks;
    private readonly ImmutableArray<INamedTypeSymbol> _errors;

    private ResultTypes(INamedTypeSymbol error, INamedTypeSymbol union, ImmutableArray<INamedTypeSymbol> tasks)
    {
        _error = error;
        _union = union;
        _tasks = tasks;
        _errors = [.. error.ContainingNamespace.GetTypeMembers().Where(type => Same(type.BaseType, error))];
    }

    /// <summary>Returns null if the project doesn't use the library.</summary>
    public static ResultTypes? Find(Compilation compilation)
    {
        var error = compilation.GetTypeByMetadataName("Arcwire.Results.Error");
        var union = compilation.GetTypeByMetadataName("System.Runtime.CompilerServices.IUnion");

        return error is null || union is null
            ? null
            : new ResultTypes(error, union,
            [
                .. new[] { "System.Threading.Tasks.Task`1", "System.Threading.Tasks.ValueTask`1" }
                    .Select(compilation.GetTypeByMetadataName)
                    .OfType<INamedTypeSymbol>(),
            ]);
    }

    public bool IsResult(ITypeSymbol? type) => Cases(type).Any(IsError);

    /// <summary>A result, or a task that returns one.</summary>
    public bool IsResultOrTask(ITypeSymbol? type) =>
        IsResult(type)
        || (type is INamedTypeSymbol { TypeArguments.Length: 1 } task
            && _tasks.Any(known => Same(known, task.OriginalDefinition))
            && IsResult(task.TypeArguments[0]));

    /// <summary>The cases that <paramref name="handled"/> leaves out, with <c>Error</c> split into each error.</summary>
    public IEnumerable<ITypeSymbol> Missing(ITypeSymbol result, IReadOnlyCollection<ITypeSymbol> handled) =>
        Cases(result)
            .SelectMany(type => Same(type, _error) ? _errors.AsEnumerable<ITypeSymbol>() : [type])
            .Where(type => !handled.Any(other => Covers(other, type)));

    private ImmutableArray<ITypeSymbol> Cases(ITypeSymbol? type)
    {
        // Result<T>? is a Nullable<Result<T>>.
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
        {
            type = nullable.TypeArguments[0];
        }

        // The interface, not [Union], because the attribute isn't visible on a union declared in this project.
        return type is INamedTypeSymbol named && named.AllInterfaces.Any(i => Same(i, _union))
            ?
            [
                .. named.InstanceConstructors
                    .Where(c => c.DeclaredAccessibility == Accessibility.Public && c.Parameters.Length == 1)
                    .Select(c => c.Parameters[0].Type),
            ]
            : [];
    }

    /// <summary>An error that is declared outside the library.</summary>
    public bool IsOwnError(INamedTypeSymbol type) =>
        IsError(type) && !Same(type, _error) && !_errors.Any(error => Same(error, type));

    public bool IsError(ITypeSymbol type) => Covers(_error, type);

    private static bool Covers(ITypeSymbol handled, ITypeSymbol type)
    {
        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (Same(handled, current))
            {
                return true;
            }
        }

        return type.AllInterfaces.Any(i => Same(handled, i));
    }

    private static bool Same(ISymbol? left, ISymbol? right) => SymbolEqualityComparer.Default.Equals(left, right);
}
