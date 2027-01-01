using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Arcwire.Results.Analyzers;

/// <summary>Recognises <c>Result</c>, <c>Result&lt;T&gt;</c> and the errors.</summary>
internal sealed class ResultTypes
{
    private readonly INamedTypeSymbol _error;
    private readonly ImmutableArray<INamedTypeSymbol> _errors;
    private readonly INamedTypeSymbol _success;
    private readonly INamedTypeSymbol _result;
    private readonly INamedTypeSymbol _resultOfT;
    private readonly ImmutableArray<INamedTypeSymbol> _tasks;

    private ResultTypes(
        INamedTypeSymbol error, INamedTypeSymbol success, INamedTypeSymbol result, INamedTypeSymbol resultOfT, ImmutableArray<INamedTypeSymbol> tasks)
    {
        _error = error;
        _errors = [.. error.ContainingNamespace.GetTypeMembers().Where(type => Same(type.BaseType, error))];
        _success = success;
        _result = result;
        _resultOfT = resultOfT;
        _tasks = tasks;
    }

    /// <summary>Returns null if the project doesn't use the library.</summary>
    public static ResultTypes? Find(Compilation compilation) =>
        compilation.GetTypeByMetadataName("Arcwire.Results.Error") is { } error
        && compilation.GetTypeByMetadataName("Arcwire.Results.Success") is { } success
        && compilation.GetTypeByMetadataName("Arcwire.Results.Result") is { } result
        && compilation.GetTypeByMetadataName("Arcwire.Results.Result`1") is { } resultOfT
            ? new ResultTypes(error, success, result, resultOfT,
            [
                .. new[] { "System.Threading.Tasks.Task`1", "System.Threading.Tasks.ValueTask`1" }
                    .Select(compilation.GetTypeByMetadataName)
                    .OfType<INamedTypeSymbol>(),
            ])
            : null;

    public bool IsResult(ITypeSymbol? type) => Success(type) is not null;

    /// <summary>A result, or a task that returns one.</summary>
    public bool IsResultOrTask(ITypeSymbol? type) =>
        IsResult(type)
        || (type is INamedTypeSymbol { TypeArguments.Length: 1 } task
            && _tasks.Any(known => Same(known, task.OriginalDefinition))
            && IsResult(task.TypeArguments[0]));

    /// <summary>The cases that <paramref name="handled"/> leaves out, with <c>Error</c> split into each error.</summary>
    public IEnumerable<ITypeSymbol> Missing(ITypeSymbol result, IReadOnlyCollection<ITypeSymbol> handled) =>
        new[] { Success(result) }
            .OfType<ITypeSymbol>()
            .Concat(_errors)
            .Where(type => !handled.Any(other => Covers(other, type)));

    public bool IsError(ITypeSymbol type) => Covers(_error, type);

    /// <summary>An error that is declared outside the library.</summary>
    public bool IsOwnError(INamedTypeSymbol type) =>
        IsError(type) && !Same(type, _error) && !_errors.Any(error => Same(error, type));

    /// <summary>What a result holds when it isn't an error, or null if the type isn't a result.</summary>
    private ITypeSymbol? Success(ITypeSymbol? type) => type switch
    {
        // Result<T>? is a Nullable<Result<T>>.
        INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable => Success(nullable.TypeArguments[0]),
        INamedTypeSymbol named when Same(named, _result) => _success,
        INamedTypeSymbol named when Same(named.OriginalDefinition, _resultOfT) => named.TypeArguments[0],
        _ => null,
    };

    /// <summary>True if <paramref name="type"/> is, inherits from or implements <paramref name="handled"/>.</summary>
    public static bool Covers(ITypeSymbol handled, ITypeSymbol type)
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

    public static bool Same(ISymbol? left, ISymbol? right) => SymbolEqualityComparer.Default.Equals(left, right);
}
