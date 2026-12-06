using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Rules;

internal static class DiagnosticRules
{
    private const string HelpLinkUri = "https://github.com/AndreiShenets/CodeAnalysis.CSharp#readme";

    internal static DiagnosticDescriptor StructurallyHonestLayout { get; } =
        new(
            DiagnosticIds.Asca0001StructuralHonesty,
            title: "Structural Honest Layout",
            messageFormat: "Use structurally honest layout",
            category: "Formatting",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: null,
            helpLinkUri: HelpLinkUri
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
            helpLinkUri: HelpLinkUri,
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
            description: null,
            helpLinkUri: HelpLinkUri
        );

    internal static DiagnosticDescriptor FinalNewline { get; } =
        new(
            DiagnosticIds.Asca0004FinalNewline,
            title: "Final newline",
            messageFormat: "Make the end of the file match insert_final_newline",
            category: "Formatting",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: null,
            helpLinkUri: HelpLinkUri
        );

    internal static DiagnosticDescriptor UnexpectedCharset { get; } =
        new(
            DiagnosticIds.Asca0005UnexpectedCharset,
            title: "Unexpected file charset",
            messageFormat: "Save the file as {0}",
            category: "Formatting",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: null,
            helpLinkUri: HelpLinkUri,
            WellKnownDiagnosticTags.CompilationEnd
        );

    internal static DiagnosticDescriptor TrailingWhitespace { get; } =
        new(
            DiagnosticIds.Asca0006TrailingWhitespace,
            title: "Trailing whitespace",
            messageFormat: "Remove trailing whitespace",
            category: "Formatting",
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: null,
            helpLinkUri: HelpLinkUri
        );
}
