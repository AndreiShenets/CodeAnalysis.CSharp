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

    extension(EnumMemberDeclarationSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this enum member declaration's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [A] [B(false)]  A  = 1
        /// // After:
        /// [A][B(false)] A = 1
        /// ]]></code></example>
        internal (EnumMemberDeclarationSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this enum member declaration's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Identifier) => InlineSeparator.Space,
                _ when right.Is(node.Identifier) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ => null
            };
    }
}
