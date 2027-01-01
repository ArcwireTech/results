using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Arcwire.Results.Analyzers;

/// <summary>Reports a call such as <c>error.WithDetail(…)</c> that does nothing, because its copy is dropped.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class DroppedErrorAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "ARC005",
        "A changed error is dropped",
        "'{0}' returns a copy and doesn't change the error, so this does nothing. Use the error it returns.",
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
                    if (((IExpressionStatementOperation)operation.Operation).Operation is IInvocationOperation call
                        && types.IsError(call.TargetMethod.ContainingType)
                        && types.IsError(call.TargetMethod.ReturnType))
                    {
                        operation.ReportDiagnostic(Diagnostic.Create(Rule, call.Syntax.GetLocation(), call.TargetMethod.Name));
                    }
                },
                OperationKind.ExpressionStatement);
        });
    }
}
