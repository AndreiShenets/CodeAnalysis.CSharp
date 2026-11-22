using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ConstructorConstraintSyntaxExtensions
{
    extension(ConstructorConstraintSyntax node)
    {
        /// <summary>
        /// Formats the owned <c>new</c> / <c>(</c> and empty <c>(</c> / <c>)</c> boundaries. Whitespace-only
        /// breaks join with no separator; already-inline spacing stays. A guarded <c>(</c> stays on its own line
        /// one level beyond the code leading the <c>new</c> line. A guarded empty interior keeps its comment one
        /// level beyond, and <c>)</c> at, the code leading the <c>(</c> line, with gaps removed. The clause owns
        /// the constraint's start; there is no width step.
        /// </summary>
        /// <example>With default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T> where T : new
        ///
        ///     (
        ///     ) { }
        /// // After:
        /// class C<T> where T : new() { }
        /// // Before:
        /// class C<T>
        ///     where T
        ///         : class,
        ///             new(
        ///
        ///         // reserved
        ///     )
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : class,
        ///             new(
        ///                 // reserved
        ///             )
        /// { }
        /// // Before and after (unchanged):
        /// class C<T> where T : new ( ) { }
        /// ]]></code></example>
        internal (ConstructorConstraintSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint openIndentCount = indentationWalker.GetIndentCount(node.OpenParenToken);
            uint closeIndentCount = indentationWalker.GetIndentCount(node.CloseParenToken);

            (ConstructorConstraintSyntax result, bool openerChanged) =
                node.ReformatHeaderBoundary(
                    node.NewKeyword,
                    node.OpenParenToken,
                    default,
                    openIndentCount,
                    options,
                    newLine,
                    cancellationToken
                );

            (result, bool closerChanged) =
                result.ReformatHeaderBoundary(
                    result.OpenParenToken,
                    result.CloseParenToken,
                    default,
                    closeIndentCount,
                    options,
                    newLine,
                    cancellationToken,
                    indentationWalker.GetLeadingTriviaIndentCount(node.CloseParenToken)
                );

            return (result, openerChanged || closerChanged);
        }

        /// <summary>
        /// Predicts whether this constraint will be multiline after formatting: a protected break remains before
        /// <c>(</c> or inside the parentheses. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// new
        /// (
        /// )                 // false: both breaks join
        /// new(
        ///     // reserved
        /// )                 // true: the comment protects the interior
        /// </code></example>
        internal bool WillBeMultiline(CancellationToken cancellationToken) =>
            node.NewKeyword.KeepsSeparatedFrom(node.OpenParenToken, cancellationToken)
            || node.OpenParenToken.KeepsSeparatedFrom(node.CloseParenToken, cancellationToken);
    }

    extension(ConstructorConstraintSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this constructor constraint's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// new ( )
        /// // After:
        /// new()
        /// ]]></code></example>
        internal (ConstructorConstraintSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this constructor constraint's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.NewKeyword) => InlineSeparator.None,
                _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                _ => null
            };
    }
}
