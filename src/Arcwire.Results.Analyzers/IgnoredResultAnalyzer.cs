using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Arcwire.Results.Analyzers;

/// <summary>Reports a call whose result is dropped, because a failure would go unnoticed.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class IgnoredResultAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "ARC001",
        "A result is ignored",
        "The result is ignored, so a failure would go unnoticed. Handle it, or assign it to '_' if that is deliberate.",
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
            if (ResultTypes.Find(start.Compilation) is not { } types)
            {
                return;
            }

            start.RegisterOperationAction(
                operation =>
                {
                    var expression = ((IExpressionStatementOperation)operation.Operation).Operation;

                    // An assignment is also an expression statement, but it keeps the result.
                    if (expression is IInvocationOperation or IAwaitOperation or IConditionalAccessOperation
                        && types.IsResultOrTask(expression.Type))
                    {
                        operation.ReportDiagnostic(Diagnostic.Create(Rule, expression.Syntax.GetLocation()));
                    }
                },
                OperationKind.ExpressionStatement);
        });
    }
}
