using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class InterpolationAlignmentClauseSyntaxExtensions
{
    extension(InterpolationAlignmentClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gap between this alignment clause's comma and value to the separator of Roslyn's default C#
        /// formatter. Line breaks around the value belong to the interpolation's layout.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// {n,  5}
        /// // After:
        /// {n,5}
        /// ]]></code></example>
        internal (InterpolationAlignmentClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this alignment clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.CommaToken) => InlineSeparator.None,
                _ => null
            };
    }
}
