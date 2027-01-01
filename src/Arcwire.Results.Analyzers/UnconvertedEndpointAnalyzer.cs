using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Arcwire.Results.Analyzers;

/// <summary>Reports an endpoint that returns a result as it is, because an error would be sent as a 200.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnconvertedEndpointAnalyzer : DiagnosticAnalyzer
{
    private static readonly DiagnosticDescriptor Rule = new(
        "ARC004",
        "An endpoint returns a result without converting it",
        "The endpoint returns a result as it is, so an error would be sent as a 200. Convert it with 'ToHttpResult'.",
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

            if (start.Compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Builder.EndpointRouteBuilderExtensions") is { } routes)
            {
                start.RegisterOperationAction(operation => AnalyzeRoute(operation, routes, types), OperationKind.Invocation);
            }

            if (start.Compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Mvc.ControllerBase") is { } controller)
            {
                var nonAction = start.Compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Mvc.NonActionAttribute");
                start.RegisterSymbolAction(symbol => AnalyzeAction(symbol, controller, nonAction, types), SymbolKind.Method);
            }
        });
    }

    /// <summary>Checks the handler given to <c>MapGet</c> and the other minimal API methods.</summary>
    private static void AnalyzeRoute(OperationAnalysisContext context, INamedTypeSymbol routes, ResultTypes types)
    {
        var call = (IInvocationOperation)context.Operation;

        if (!Same(call.TargetMethod.ContainingType, routes))
        {
            return;
        }

        foreach (var argument in call.Arguments)
        {
            var handler = argument.Value;

            // The parameter is a plain Delegate, so the type with the return value is under the conversion.
            while (handler is IConversionOperation conversion)
            {
                handler = conversion.Operand;
            }

            if (handler.Type is INamedTypeSymbol { DelegateInvokeMethod: { } invoke } && types.IsResultOrTask(invoke.ReturnType))
            {
                context.ReportDiagnostic(Diagnostic.Create(Rule, handler.Syntax.GetLocation()));
            }
        }
    }

    /// <summary>Checks the public methods of controllers.</summary>
    private static void AnalyzeAction(
        SymbolAnalysisContext context, INamedTypeSymbol controller, INamedTypeSymbol? nonAction, ResultTypes types)
    {
        var method = (IMethodSymbol)context.Symbol;

        if (method is { MethodKind: MethodKind.Ordinary, DeclaredAccessibility: Accessibility.Public, IsStatic: false }
            && types.IsResultOrTask(method.ReturnType)
            && InheritsFrom(method.ContainingType, controller)
            && !method.GetAttributes().Any(attribute => Same(attribute.AttributeClass, nonAction)))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, method.Locations[0]));
        }
    }

    private static bool InheritsFrom(INamedTypeSymbol type, INamedTypeSymbol ancestor)
    {
        for (var current = type.BaseType; current is not null; current = current.BaseType)
        {
            if (Same(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Same(ISymbol? left, ISymbol? right) => SymbolEqualityComparer.Default.Equals(left, right);
}
