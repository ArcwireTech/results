using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Arcwire.Results.Analyzers;

/// <summary>Reports an endpoint that returns a result as it is, because an error would be sent as a 200.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class UnconvertedEndpointAnalyzer() : ResultAnalyzer(Rule)
{
    private static readonly DiagnosticDescriptor Rule = new(
        "ARC004",
        "An endpoint returns a result without converting it",
        "The endpoint returns a result as it is, so an error would be sent as a 200. Convert it with 'ToHttp'.",
        "Usage",
        DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    private protected override void Start(CompilationStartAnalysisContext context, ResultTypes types)
    {
        if (context.Compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Builder.EndpointRouteBuilderExtensions") is { } routes)
        {
            context.RegisterOperationAction(operation => AnalyzeRoute(operation, routes, types), OperationKind.Invocation);
        }

        if (context.Compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Mvc.ControllerBase") is { } controller)
        {
            var nonAction = context.Compilation.GetTypeByMetadataName("Microsoft.AspNetCore.Mvc.NonActionAttribute");
            context.RegisterSymbolAction(symbol => AnalyzeAction(symbol, controller, nonAction, types), SymbolKind.Method);
        }
    }

    /// <summary>Checks the handler given to <c>MapGet</c> and the other minimal API methods.</summary>
    private static void AnalyzeRoute(OperationAnalysisContext context, INamedTypeSymbol routes, ResultTypes types)
    {
        var call = (IInvocationOperation)context.Operation;

        if (!ResultTypes.Same(call.TargetMethod.ContainingType, routes))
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
            && ResultTypes.Covers(controller, method.ContainingType)
            && !method.GetAttributes().Any(attribute => ResultTypes.Same(attribute.AttributeClass, nonAction)))
        {
            context.ReportDiagnostic(Diagnostic.Create(Rule, method.Locations[0]));
        }
    }
}
