using Microsoft.CodeAnalysis;

namespace CodeAnalysis.CSharp.Rules;

public static class DiagnosticRules
{
    public static DiagnosticDescriptor StructurallyHonestLayout { get; } =
        new(
            DiagnosticIds.Asca0001StructuralHonesty,
            title: "Structural Honest Layout",
            messageFormat: "Use structurally honest layout",
            category: "Formatting",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: null,
            DiagnosticIds.Asca0001StructuralHonesty
        );
}
