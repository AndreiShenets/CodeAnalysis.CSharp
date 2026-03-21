using System.Collections.Frozen;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Analyzers.Rules;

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

    public static IReadOnlyList<DiagnosticDescriptor> All { get; } =
        [
            StructurallyHonestLayout
        ];

    public static IReadOnlyDictionary<string, DiagnosticDescriptor> ById { get; } =
        All.ToFrozenDictionary(static rule => rule.Id);
}
