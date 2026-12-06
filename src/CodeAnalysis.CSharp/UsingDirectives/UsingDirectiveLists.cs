using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.UsingDirectives;

internal static class UsingDirectiveLists
{
    /// <summary>Returns the usings of a compilation unit or namespace.</summary>
    internal static SyntaxList<UsingDirectiveSyntax> GetUsings(this SyntaxNode container) =>
        container switch
        {
            CompilationUnitSyntax compilationUnit => compilationUnit.Usings,
            BaseNamespaceDeclarationSyntax namespaceDeclaration => namespaceDeclaration.Usings,
            _ => default
        };

    /// <summary>Finds the using a diagnostic marks. A lone using can share its span with the whole file.</summary>
    internal static UsingDirectiveSyntax? FindUsing(this SyntaxNode root, TextSpan span) =>
        root.FindToken(span.Start)
            .Parent
            ?.FirstAncestorOrSelf<UsingDirectiveSyntax>();

    /// <summary>
    /// Finds the first using that is out of order or follows a blank line. A list with a preprocessor directive inside
    /// it has none, because moving a using across the directive could change its meaning.
    /// </summary>
    internal static UsingDirectiveSyntax? FindFirstUnsorted(this SyntaxList<UsingDirectiveSyntax> usings)
    {
        if (usings.Count < 2
            || HasInnerPreprocessorDirective(usings)
        )
        {
            return null;
        }

        for (int index = 1; index < usings.Count; index++)
        {
            if (usings[index].GetLeadingTrivia().HasBlankLine()
                || UsingDirectiveComparer.Instance.Compare(usings[index - 1], usings[index])
                    > 0
            )
            {
                return usings[index];
            }
        }

        return null;
    }

    private static bool HasInnerPreprocessorDirective(SyntaxList<UsingDirectiveSyntax> usings) =>
        usings.Any(static directive => directive.ContainsDirectives)
        && usings
            .SelectMany(static directive => directive.DescendantTokens())
            .Skip(1)
            .Any(static token => token.ContainsDirectives);
}
