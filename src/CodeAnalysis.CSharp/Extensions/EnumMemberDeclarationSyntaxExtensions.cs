using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class EnumMemberDeclarationSyntaxExtensions
{
    /// <summary>
    /// Formats exterior attribute-sequence boundaries and the following identifier at the member baseline.
    /// The containing enum places the first member token and separators; attribute-list and value-clause
    /// interiors remain child-owned. Shared sequence formatting preserves inline layouts that fit.
    /// A value equals alone on its line joins the identifier with one space at a whitespace-only boundary.
    /// </summary>
    /// <example>
    /// <code>
    /// // Before:
    /// enum E
    /// {
    ///     Value
    ///         =
    ///             1,
    /// }
    /// // After the member's join; the value clause then places its value:
    /// enum E
    /// {
    ///     Value =
    ///             1,
    /// }
    /// </code></example>
    internal static (EnumMemberDeclarationSyntax Node, bool Changed) ReformatLayout(
        this EnumMemberDeclarationSyntax node,
        FormattingOptions options,
        StructuralHonestyIndentationWalker indentationWalker,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken
    )
    {
        uint indentCount = indentationWalker.GetIndentCount(node);

        (EnumMemberDeclarationSyntax result, bool joined) =
            node.EqualsValue is { } clause
                ? node.JoinLoneEquals(clause, cancellationToken)
                : (node, false);

        (result, bool changed) = result.ReformatAttributeSequence(options, indentCount, newLine, cancellationToken);

        return (result, joined || changed);
    }
}
