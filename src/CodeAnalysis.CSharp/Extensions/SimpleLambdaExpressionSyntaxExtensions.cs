using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class SimpleLambdaExpressionSyntaxExtensions
{
    /// <summary>Header parts are the modifiers and the parameter, which ends the header.</summary>
    private static readonly AnonymousFunctionShape<SimpleLambdaExpressionSyntax> Shape =
        new(
            GetHeader: static lambda => GetHeaderParts(lambda),
            GetNameComponent: static lambda => lambda.Parameter,
            GetWidthParts: static lambda => GetHeaderParts(lambda),
            GetJoinedOpener: static _ => default,
            GetParameterList: static _ => null,
            GetReturnType: static _ => null
        );

    extension(SimpleLambdaExpressionSyntax node)
    {
        /// <summary>
        /// Formats the lambda's header, arrow and body boundaries through the shared anonymous-function layout.
        /// An attributed simple lambda (<c>[A] x => x</c>, CS8916) stays unchanged.
        /// </summary>
        /// <example>At B = 0:
        /// <code><![CDATA[
        /// // Before:
        /// static
        /// x => {
        ///     return x;
        /// }
        /// // After:
        /// static
        ///     x =>
        /// {
        ///     return x;
        /// }
        /// ]]></code></example>
        internal (SimpleLambdaExpressionSyntax Node, bool Changed) ReformatLayout(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            SyntaxTrivia newLine,
            CancellationToken cancellationToken
        ) =>
            node.AttributeLists.Count > 0
                ? (node, false)
                : node.ReformatFunctionLayout(Shape, options, indentationWalker, newLine, cancellationToken);

        /// <summary>Predicts multiline layout through the shared anonymous-function prediction.</summary>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.AttributeLists.Count > 0
                ? node.HasMultilineSpan(cancellationToken)
                : node.WillFunctionBeMultiline(Shape, options, indentationWalker, cancellationToken);
    }

    private static List<SyntaxNodeOrToken> GetHeaderParts(SimpleLambdaExpressionSyntax lambda) =>
        [.. lambda.Modifiers, lambda.Parameter];

    extension(SimpleLambdaExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this simple lambda expression's own parts to the separators of Roslyn's default
        /// C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// static  async  x  =>  x
        /// // After:
        /// static async x => x
        /// ]]></code></example>
        internal (SimpleLambdaExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this simple lambda expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.Parameter) => InlineSeparator.Space,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.ArrowToken) => InlineSeparator.Space,
                _ when left.Is(node.AsyncKeyword) => InlineSeparator.Space,
                _ => null
            };
    }
}
