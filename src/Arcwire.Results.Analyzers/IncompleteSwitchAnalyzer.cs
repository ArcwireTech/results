using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Arcwire.Results.Analyzers;

/// <summary>Reports a switch statement that misses a case. The compiler only checks switch expressions.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class IncompleteSwitchAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "ARC002",
        "A switch statement doesn't handle every case",
        "The switch statement doesn't handle {0}",
        "Usage",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => [Rule];

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            if (ResultTypes.Find(start.Compilation) is { } types)
            {
                start.RegisterOperationAction(operation => Analyze(operation, types), OperationKind.Switch);
            }
        });
    }

    private static void Analyze(OperationAnalysisContext context, ResultTypes types)
    {
        var statement = (ISwitchOperation)context.Operation;

        if (statement.Value.Type is not { } result || !types.IsResult(result))
        {
            return;
        }

        var handled = new List<ITypeSymbol>();

        foreach (var clause in statement.Cases.SelectMany(section => section.Clauses))
        {
            if (clause is IDefaultCaseClauseOperation)
            {
                return;
            }

            if (clause is IPatternCaseClauseOperation { Guard: null } pattern && !Collect(pattern.Pattern, handled))
            {
                return;
            }
        }

        var missing = types.Missing(result, handled).Select(type => $"'{type.Name}'").ToArray();

        if (missing.Length > 0)
        {
            context.ReportDiagnostic(Diagnostic.Create(
                Rule, statement.Syntax.GetFirstToken().GetLocation(), string.Join(", ", missing)));
        }
    }

    /// <summary>Adds the types that a pattern always matches. Returns false if it matches everything.</summary>
    private static bool Collect(IPatternOperation pattern, List<ITypeSymbol> handled)
    {
        switch (pattern)
        {
            case IDiscardPatternOperation or IDeclarationPatternOperation { MatchesNull: true }:
                return false;

            case IBinaryPatternOperation { OperatorKind: BinaryOperatorKind.Or } either:
                return Collect(either.LeftPattern, handled) && Collect(either.RightPattern, handled);

            case ITypePatternOperation type:
                handled.Add(type.MatchedType);
                return true;

            case IDeclarationPatternOperation { MatchedType: { } type }:
                handled.Add(type);
                return true;

            // Order { } matches every order, but Order { Shipped: true } doesn't.
            case IRecursivePatternOperation
            {
                MatchedType: { } type,
                DeconstructionSubpatterns.IsEmpty: true,
                PropertySubpatterns.IsEmpty: true,
            }:
                handled.Add(type);
                return true;

            default:
                return true;
        }
    }
}
