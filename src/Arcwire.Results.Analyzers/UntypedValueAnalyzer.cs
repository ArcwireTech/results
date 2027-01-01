using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Arcwire.Results.Analyzers;

/// <summary>Suggests an alternative to <c>result.Value</c>, which is an untyped object that may be an error.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UntypedValueAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "ARC003",
        "The untyped value of a result is read",
        "'Value' is an untyped object that may be an error. Use a switch or 'TryGet' instead.",
        "Usage",
        DiagnosticSeverity.Info,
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
                    var reference = (IPropertyReferenceOperation)operation.Operation;

                    if (!reference.IsImplicit && reference.Property.Name == "Value" && types.IsResult(reference.Property.ContainingType))
                    {
                        operation.ReportDiagnostic(Diagnostic.Create(Rule, reference.Syntax.GetLocation()));
                    }
                },
                OperationKind.PropertyReference);
        });
    }
}
