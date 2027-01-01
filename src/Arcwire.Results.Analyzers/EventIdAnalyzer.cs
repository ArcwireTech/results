using System.Collections.Concurrent;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Arcwire.Results.Analyzers;

/// <summary>Reports an error type that doesn't have an event ID of its own, because the logs couldn't tell it apart.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class EventIdAnalyzer : DiagnosticAnalyzer
{
    private const int FirstAvailable = 1000;

    private static readonly DiagnosticDescriptor Rule = new(
        "ARC003",
        "An error needs an event ID of its own",
        "{0}",
        "Usage",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            if (ResultTypes.Find(start.Compilation) is not { } types)
            {
                return;
            }

            var ids = new ConcurrentBag<(int Id, INamedTypeSymbol Type, Location Location)>();

            start.RegisterSymbolAction(symbol => FindMissing(symbol, types), SymbolKind.NamedType);
            start.RegisterOperationAction(operation => Collect(operation, types, ids), OperationKind.Return, OperationKind.PropertyInitializer);
            start.RegisterCompilationEndAction(end => FindDuplicates(end, ids));
        });
    }

    private static void FindMissing(SymbolAnalysisContext context, ResultTypes types)
    {
        var type = (INamedTypeSymbol)context.Symbol;

        // An inherited ID isn't enough, because the type would share it with its parent.
        if (!type.IsAbstract && types.IsOwnError(type) && !type.GetMembers("EventId").OfType<IPropertySymbol>().Any())
        {
            Report(context.ReportDiagnostic, type.Locations[0], $"'{type.Name}' needs an event ID of its own. Override 'EventId'.");
        }
    }

    /// <summary>Notes the ID that an error returns, from a getter or from an initialiser.</summary>
    private static void Collect(
        OperationAnalysisContext context, ResultTypes types, ConcurrentBag<(int Id, INamedTypeSymbol Type, Location Location)> ids)
    {
        var property = context.ContainingSymbol is IMethodSymbol { AssociatedSymbol: { } associated } ? associated : context.ContainingSymbol;

        if (property is not IPropertySymbol { Name: "EventId", ContainingType: { IsAbstract: false } type } || !types.IsOwnError(type))
        {
            return;
        }

        var value = context.Operation switch
        {
            IReturnOperation returned => returned.ReturnedValue,
            IPropertyInitializerOperation initializer => initializer.Value,
            _ => null,
        };

        if (value is null)
        {
            return;
        }

        var location = value.Syntax.GetLocation();

        if (value.ConstantValue is not { HasValue: true, Value: int id })
        {
            Report(context.ReportDiagnostic, location, $"The event ID of '{type.Name}' has to be a constant, so that it can be checked");
        }
        else if (id < FirstAvailable)
        {
            Report(context.ReportDiagnostic, location, $"The event ID of '{type.Name}' has to be {FirstAvailable} or more, because the library uses the numbers below that");
        }
        else
        {
            ids.Add((id, type, location));
        }
    }

    private static void FindDuplicates(
        CompilationAnalysisContext context, ConcurrentBag<(int Id, INamedTypeSymbol Type, Location Location)> ids)
    {
        foreach (var group in ids.GroupBy(entry => entry.Id))
        {
            foreach (var (id, type, location) in group)
            {
                var others = group
                    .Where(other => !SymbolEqualityComparer.Default.Equals(other.Type, type))
                    .Select(other => $"'{other.Type.ToDisplayString()}'")
                    .Distinct()
                    .OrderBy(name => name, StringComparer.Ordinal)
                    .ToArray();

                if (others.Length > 0)
                {
                    Report(context.ReportDiagnostic, location, $"'{type.Name}' has the same event ID as {string.Join(", ", others)}");
                }
            }
        }
    }

    private static void Report(Action<Diagnostic> report, Location location, string message) =>
        report(Diagnostic.Create(Rule, location, message));
}
