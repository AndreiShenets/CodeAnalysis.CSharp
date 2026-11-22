using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ClassOrStructConstraintSyntaxExtensions
{
    extension(ClassOrStructConstraintSyntax node)
    {
        /// <summary>
        /// Formats the owned keyword / <c>?</c> boundary. A whitespace-only break joins with no separator;
        /// already-inline spacing stays. Protective trivia keeps <c>?</c> on its own line one level beyond the
        /// code leading the keyword's line, with gaps removed. The clause owns the constraint's start; there is no
        /// width step.
        /// </summary>
        /// <example>With default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T> where T : class
        ///
        ///     ? { }
        /// // After:
        /// class C<T> where T : class? { }
        /// // Before:
        /// class C<T>
        ///     where T
        ///         : class // keep
        ///
        ///     ?
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : class // keep
        ///             ?
        /// { }
        /// // Before and after (unchanged):
        /// class C<T> where T : class ? { }
        /// ]]></code></example>
        internal (ClassOrStructConstraintSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.QuestionToken.RawKind == 0
                ? (node, false)
                : node.ReformatHeaderBoundary(
                    node.ClassOrStructKeyword,
                    node.QuestionToken,
                    default,
                    indentationWalker.GetIndentCount(node.QuestionToken),
                    options,
                    newLine,
                    cancellationToken
                );

        /// <summary>
        /// Predicts whether this constraint will be multiline after formatting: a protected <c>?</c> break
        /// remains. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// class
        ///     ?             // false: the break joins
        /// class // keep
        ///     ?             // true: the guarded break remains
        /// </code></example>
        internal bool WillBeMultiline(CancellationToken cancellationToken) =>
            node.QuestionToken.RawKind != 0
            && node.ClassOrStructKeyword.KeepsSeparatedFrom(node.QuestionToken, cancellationToken);
    }

    extension(ClassOrStructConstraintSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this class or struct constraint's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// class ?
        /// // After:
        /// class?
        /// ]]></code></example>
        internal (ClassOrStructConstraintSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this class or struct constraint's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ClassOrStructKeyword) => InlineSeparator.None,
                _ => null
            };
    }
}
