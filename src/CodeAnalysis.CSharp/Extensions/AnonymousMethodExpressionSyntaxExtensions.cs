using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AnonymousMethodExpressionSyntaxExtensions
{
    /// <summary>
    /// Header parts are the modifiers, <c>delegate</c> and the optional parameter list, which stays attached to
    /// <c>delegate</c>: a whitespace-only break before it joins, and width moves <c>delegate</c> with its list.
    /// </summary>
    private static readonly AnonymousFunctionShape<AnonymousMethodExpressionSyntax> Shape =
        new(
            GetHeader: static method => GetHeaderParts(method),
            GetNameComponent: static _ => null,
            GetWidthParts: static method => [.. method.Modifiers, method.DelegateKeyword],
            GetJoinedOpener: static method => method.ParameterList?.OpenParenToken ?? default,
            GetParameterList: static method => method.ParameterList,
            GetReturnType: static _ => null
        );

    extension(AnonymousMethodExpressionSyntax node)
    {
        /// <summary>
        /// Formats the anonymous method's header and block boundaries through the shared anonymous-function layout.
        /// </summary>
        /// <example>At B = 0:
        /// <code><![CDATA[
        /// // Before:
        /// static
        /// delegate
        ///     (int x) { }
        /// // After:
        /// static
        ///     delegate (int x)
        /// { }
        /// ]]></code></example>
        internal (AnonymousMethodExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.ReformatFunctionLayout(Shape, options, indentationWalker, newLine, cancellationToken);

        /// <summary>Predicts multiline layout through the shared anonymous-function prediction.</summary>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.WillFunctionBeMultiline(Shape, options, indentationWalker, cancellationToken);
    }

    private static List<SyntaxNodeOrToken> GetHeaderParts(AnonymousMethodExpressionSyntax method)
    {
        List<SyntaxNodeOrToken> parts = [.. method.Modifiers, method.DelegateKeyword];

        if (method.ParameterList is not null)
        {
            parts.Add(method.ParameterList);
        }

        return parts;
    }

    extension(AnonymousMethodExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this anonymous method expression's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// static  async  delegate  (int x)  { }
        /// // After:
        /// static async delegate (int x) { }
        /// ]]></code></example>
        internal (AnonymousMethodExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this anonymous method expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.DelegateKeyword) => InlineSeparator.Space,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.ParameterList) => InlineSeparator.Space,
                _ when left.Is(node.AsyncKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
