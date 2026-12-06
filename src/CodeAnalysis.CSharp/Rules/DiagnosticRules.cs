using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Rules;

internal static class DiagnosticRules
{
    internal static DiagnosticDescriptor StructurallyHonestLayout { get; } =
        new(
            DiagnosticIds.Asca0001StructuralHonesty,
            title: "Structural Honest Layout",
            messageFormat: "Use structurally honest layout",
            category: "Formatting",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: null,
            helpLinkUri: "https://github.com/AndreiShenets/CodeAnalysis.CSharp#readme"
        );

    internal static DiagnosticDescriptor UnusedUsing { get; } =
        new(
            DiagnosticIds.Asca0002UnusedUsing,
            title: "Unused using directive",
            messageFormat: "Remove the unused using directive",
            category: "Style",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: null,
            helpLinkUri: null,
            WellKnownDiagnosticTags.Unnecessary
        );

    internal static DiagnosticDescriptor UnsortedUsings { get; } =
        new(
            DiagnosticIds.Asca0003UnsortedUsings,
            title: "Unsorted using directives",
            messageFormat: "Sort using directives and remove blank lines between them",
            category: "Formatting",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: null
        );
}
