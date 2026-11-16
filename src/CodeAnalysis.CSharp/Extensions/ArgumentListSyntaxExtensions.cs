using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ArgumentListSyntaxExtensions
{
    extension(ArgumentListSyntax node)
    {
        /// <summary>
        /// Joins selected whitespace-only boundaries and normalizes owned layout before measuring list width.
        /// Chops nonempty lists for authored multiline shape or an overlong current opener line.
        /// </summary>
        /// <remarks>
        /// Preserves parent-owned placement, argument interiors and already-inline spacing.
        /// Read-only walker measurement retains current registered parent context after placement or attachment changes.
        /// </remarks>
        /// <example>With default indentation and max_line_length = 27:
        /// <code>
        /// // Before:
        /// System.Console.WriteLine(1);
        /// // After:
        /// System.Console.WriteLine(
        ///     1
        /// );
        /// </code></example>
        internal (ArgumentListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            uint indentCount = indentationWalker.GetIndentCount(node);

            (ArgumentListSyntax result, bool normalized) =
                node.Reformat(options, indentCount, false, newLine, cancellationToken);

            bool widthChanged = false;

            if (!result.IsMultiline(cancellationToken)
                && node.WillChop(result, options, indentationWalker, cancellationToken)
            )
            {
                (result, widthChanged) =
                    result.Reformat(options, indentCount, true, newLine, cancellationToken);
            }

            return (result, normalized || widthChanged);
        }

        /// <summary>
        /// Predicts whether this list will be multiline after its own formatting at its current position: it already
        /// spans lines, or <see cref="WillChop"/> chops it. Read-only.
        /// </summary>
        /// <example><c>M(x =&gt; { return x; })</c> returns true; <c>M(1)</c> at default width returns false.</example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasMultilineSpan(cancellationToken)
            || node.WillChop(node, options, indentationWalker, cancellationToken);

        /// <summary>
        /// Decides chopping of a nonempty compact list: an argument will become multiline, a chain hop's list holds
        /// an argument chain of at least two call segments, or the candidate's line exceeds width in the list's
        /// parent context. In an expanding call chain the line is the list's own hop line, as the chain lays it out.
        /// Arguments are asked on this original list, never on the detached candidate.
        /// </summary>
        /// <example><c>M(x =&gt; { return x; })</c> and <c>items.FilterBy(other.FilterBy(value).OrderBy(value))</c>
        /// return true; <c>M()</c> always returns false.</example>
        private bool WillChop(
            ArgumentListSyntax candidate,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            if (candidate.Arguments.Count == 0)
            {
                return false;
            }

            if (node.Arguments.Any(argument => argument.WillBeMultiline(options, indentationWalker, cancellationToken)))
            {
                return true;
            }

            SyntaxNode contextual = indentationWalker.GetInContext(node, candidate);
            AccessChain? chain = AccessChain.ForBlock(contextual);

            if (chain?.HasNestedCallChain(contextual) == true)
            {
                return true;
            }

            return chain?.IsBlockLineExceeded(contextual, options, indentationWalker, cancellationToken)
                ?? IsCompactTypeArgumentLineExceeded((ArgumentListSyntax)contextual, options, cancellationToken)
                ?? indentationWalker.IsMaxLineLengthExceeded(node, candidate, options);
        }

        /// <summary>
        /// Normalizes argument, comma and closer boundaries at the supplied opener baseline, with optional chopping.
        /// A caller coordinating width separately can normalize without expanding a compact nonempty list.
        /// </summary>
        /// <remarks>Preserves opener placement and argument interiors. Comments protect separated commas and empty
        /// interiors from joining; standalone closer comments use the interior level while the closer returns to baseline.</remarks>
        /// <example>At opener level 2 with four spaces:
        /// <code>
        /// // Before:
        ///         : base(
        /// first, second)
        /// // After:
        ///         : base(
        ///             first,
        ///             second
        ///         )
        /// </code></example>
        internal (ArgumentListSyntax Node, bool Changed) Reformat(
            FormattingOptions options,
            uint indentCount,
            bool expandForWidth,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        )
        {
            bool expanded = node.IsMultiline(cancellationToken) || (expandForWidth && node.Arguments.Count > 0);

            (ArgumentListSyntax result, bool joined) = node.JoinOwnedBoundaries(cancellationToken);

            if (result.Arguments.Count == 0)
            {
                expanded = result.IsMultiline(cancellationToken);
            }

            (result, bool normalized) =
                result.ReformatSeparatedListBoundaries(
                    result.OpenParenToken,
                    result.Arguments.GetWithSeparators(),
                    result.CloseParenToken,
                    options,
                    indentCount,
                    expanded,
                    newLine,
                    cancellationToken
                );

            return (result, joined || normalized);
        }

        /// <summary>
        /// Selects argument/comma boundaries and empty interiors for whitespace-only joining without separators.
        /// Changes boundary trivia only; non-whitespace guards and delegated interiors remain untouched.
        /// </summary>
        /// <example>Before normalization, with any indentation options:
        /// <code>
        /// // Before:
        /// System.Math.Max(
        ///     1
        ///     , 2
        /// );
        /// // After this operation only:
        /// System.Math.Max(
        ///     1, 2
        /// );
        /// // Before:
        /// System.Console.WriteLine(
        /// );
        /// // After:
        /// System.Console.WriteLine();
        /// // Before and after (unchanged: the comment protects the empty interior):
        /// System.Console.WriteLine(
        ///     // reserved
        /// );
        /// </code></example>
        private (ArgumentListSyntax Node, bool Changed) JoinOwnedBoundaries(CancellationToken cancellationToken)
        {
            Dictionary<SyntaxToken, SyntaxToken> replacements = [];

            if (node.Arguments.Count == 0)
            {
                Join(node.OpenParenToken, node.CloseParenToken);
            }
            else
            {
                for (int index = 0; index < node.Arguments.SeparatorCount; index++)
                {
                    Join(node.Arguments[index].GetLastToken(), node.Arguments.GetSeparator(index));
                }
            }

            return replacements.Count == 0
                ? (node, false)
                : (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true);

            void Join(SyntaxToken previous, SyntaxToken following)
            {
                (SyntaxTriviaList trailing, SyntaxTriviaList leading, bool changed) =
                    previous.JoinWhitespaceOnlyBoundary(following, default, cancellationToken);

                if (changed)
                {
                    replacements[previous] = previous.WithTrailingTrivia(trailing);
                    replacements[following] = following.WithLeadingTrivia(leading);
                }
            }
        }

        private bool IsMultiline(CancellationToken cancellationToken) =>
            !node.OpenParenToken.Span.ConnectsOnTheSameLineWith(
                node.CloseParenToken.Span,
                node.SyntaxTree,
                cancellationToken
            );
    }

    /// <summary>
    /// Measures a list's line as if the multiline type argument list of its callee or created type were compact,
    /// since type arguments chop only after value arguments: the list decides first, on the line it had before
    /// them. Returns null when no multiline type list ends on the list's opener line.
    /// </summary>
    /// <example>At max_line_length = 36 and statement level 2, <c>(1, "a")</c> after
    /// <c>System.Tuple.Create&lt;</c> / <c>int,</c> / <c>string</c> / <c>&gt;</c> measures
    /// <c>System.Tuple.Create&lt;int, string&gt;(1, "a");</c>: true. <c>(1)</c> after <c>new System.Tuple&lt;</c> /
    /// <c>int</c> / <c>&gt;</c> measures <c>new System.Tuple&lt;int&gt;(1);</c>: false.</example>
    private static bool? IsCompactTypeArgumentLineExceeded(
        ArgumentListSyntax list,
        FormattingOptions options,
        CancellationToken cancellationToken
    )
    {
        if (GetTypeArgumentList(list.Parent) is not { } typeArguments
            || !typeArguments.HasMultilineSpan(cancellationToken)
            || !typeArguments.GreaterThanToken.Span.ConnectsOnTheSameLineWith(
                list.OpenParenToken.Span,
                list.SyntaxTree,
                cancellationToken
            )
        )
        {
            return null;
        }

        TypeArgumentListSyntax compact =
            typeArguments.NormalizeWhitespace()
                .WithLeadingTrivia(typeArguments.GetLeadingTrivia())
                .WithTrailingTrivia(typeArguments.GetTrailingTrivia());

        SyntaxNode root = list.AncestorsAndSelf().Last().ReplaceNode(typeArguments, compact);
        int shift = typeArguments.FullSpan.Length - compact.FullSpan.Length;

        return root.FindToken(list.OpenParenToken.SpanStart - shift).IsMaxLineLengthExceeded(options, cancellationToken);
    }

    /// <summary>
    /// Returns the type argument list of the name a call, creation or primary base applies its argument list to,
    /// reached through qualified, alias-qualified, member-access or member-binding names, or null.
    /// </summary>
    /// <example><c>&lt;int, string&gt;</c> for the host of <c>(1, "a")</c> in
    /// <c>System.Tuple.Create&lt;int, string&gt;(1, "a")</c>; null for <c>M(1)</c>.</example>
    private static TypeArgumentListSyntax? GetTypeArgumentList(SyntaxNode? host) =>
        host switch
        {
            InvocationExpressionSyntax invocation => GetNameTypeArgumentList(invocation.Expression),
            ObjectCreationExpressionSyntax creation => GetNameTypeArgumentList(creation.Type),
            PrimaryConstructorBaseTypeSyntax entry => GetNameTypeArgumentList(entry.Type),
            _ => null
        };

    private static TypeArgumentListSyntax? GetNameTypeArgumentList(SyntaxNode name) =>
        name switch
        {
            GenericNameSyntax generic => generic.TypeArgumentList,
            QualifiedNameSyntax qualified => GetNameTypeArgumentList(qualified.Right),
            AliasQualifiedNameSyntax alias => GetNameTypeArgumentList(alias.Name),
            MemberAccessExpressionSyntax access => GetNameTypeArgumentList(access.Name),
            MemberBindingExpressionSyntax binding => GetNameTypeArgumentList(binding.Name),
            _ => null
        };

}
