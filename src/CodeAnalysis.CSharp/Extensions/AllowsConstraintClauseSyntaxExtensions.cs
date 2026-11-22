using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AllowsConstraintClauseSyntaxExtensions
{
    extension(AllowsConstraintClauseSyntax node)
    {
        /// <summary>
        /// Formats the owned <c>allows</c> / first-constraint boundary without joining: an authored break stays
        /// with gaps removed, one level beyond the code leading the <c>allows</c> line. The first constraint starts
        /// that line when it will be multiline, or while the <c>allows</c> line is overlong; it moves whole, and its
        /// own parts stay with it. Commas have no behavior: only one allows constraint compiles. The enclosing
        /// clause owns this constraint's start.
        /// </summary>
        /// <example>With default options:
        /// <code><![CDATA[
        /// // Before:
        /// class C<T>
        ///     where T
        ///         : allows
        ///
        ///     ref struct
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : allows
        ///             ref struct
        /// { }
        /// // Before:
        /// class C<T>
        ///     where T
        ///         : allows ref
        ///             struct
        /// { }
        /// // After:
        /// class C<T>
        ///     where T
        ///         : allows
        ///             ref
        ///             struct
        /// { }
        /// // Before and after (unchanged at default width):
        /// class C<T> where T : allows  ref struct { }
        /// ]]></code></example>
        internal (AllowsConstraintClauseSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            if (node.Constraints.Count == 0)
            {
                return (node, false);
            }

            AllowsConstraintSyntax first = node.Constraints[0];
            uint constraintIndentCount = indentationWalker.GetIndentCount(first);

            (AllowsConstraintClauseSyntax result, bool changed) =
                node.ReformatBoundaries(
                    [node.AllowsKeyword, first],
                    BoundaryLayout.Structural(
                        constraintIndentCount,
                        breakRequired: first.WillBeMultiline(cancellationToken)
                    ),
                    options,
                    newLine,
                    cancellationToken
                );

            SyntaxToken firstStart = result.Constraints[0].GetFirstToken();

            if (!result.AllowsKeyword.Span.ConnectsOnTheSameLineWith(
                    firstStart.Span,
                    result.SyntaxTree,
                    cancellationToken
                )
                || !indentationWalker.IsMaxLineLengthExceeded(node, result, firstStart, options)
            )
            {
                return (result, changed);
            }

            (result, _) =
                result.ReformatBoundaries(
                    [result.AllowsKeyword, result.Constraints[0]],
                    BoundaryLayout.Structural(constraintIndentCount, breakRequired: true),
                    options,
                    newLine,
                    cancellationToken
                );

            return (result, true);
        }

        /// <summary>
        /// Predicts whether this constraint will be multiline after formatting: an authored <c>allows</c> /
        /// first-constraint break remains, or the first constraint will be multiline. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// allows ref struct // false
        /// allows
        ///     ref struct    // true
        /// allows ref
        ///     struct        // true: the first constraint stays multiline
        /// </code></example>
        internal bool WillBeMultiline(CancellationToken cancellationToken) =>
            node.Constraints.Count > 0
            && (
                !node.AllowsKeyword.Span.ConnectsOnTheSameLineWith(
                    node.Constraints[0].GetFirstToken().Span,
                    node.SyntaxTree,
                    cancellationToken
                )
                || node.Constraints[0].WillBeMultiline(cancellationToken)
            );
    }

    extension(AllowsConstraintSyntax constraint)
    {
        /// <summary>
        /// Predicts whether an allows constraint will be multiline after its own formatting, from its own tokens.
        /// Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// ref struct        // false
        /// ref
        /// struct            // true
        /// </code></example>
        private bool WillBeMultiline(CancellationToken cancellationToken) =>
            constraint is RefStructConstraintSyntax refStruct
                ? refStruct.WillBeMultiline(cancellationToken)
                : constraint.HasMultilineSpan(cancellationToken);
    }

    extension(AllowsConstraintClauseSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this allows constraint clause's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// allows  ref struct
        /// // After:
        /// allows ref struct
        /// ]]></code></example>
        internal (AllowsConstraintClauseSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this allows constraint clause's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.AllowsKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
