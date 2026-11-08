using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MultilinePredictionExtensions
{
    extension(SyntaxNode node)
    {
        /// <summary>
        /// Predicts whether a direct child will be multiline after its own formatting at its current position.
        /// Each supported owner answers from its own layout rules, asking only its direct children through this
        /// dispatcher; other syntax answers from its current span. Read-only: nothing is registered or applied.
        /// </summary>
        /// <remarks>Call on a part with its enclosing context intact: an original or registered child, not a
        /// detached intermediate snapshot.</remarks>
        /// <example><code><![CDATA[
        /// () => { return 0; }   // true: the block body will expand
        /// M(() => 0)            // false at default width
        /// M(x => { return x; }) // true: the argument will become multiline, so the list chops
        /// ]]></code></example>
        internal bool WillBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node switch
            {
                ParenthesizedLambdaExpressionSyntax lambda
                    => lambda.WillLambdaBeMultiline(options, indentationWalker, cancellationToken),
                SimpleLambdaExpressionSyntax lambda
                    => lambda.WillLambdaBeMultiline(options, indentationWalker, cancellationToken),
                AnonymousMethodExpressionSyntax method
                    => method.WillMethodBeMultiline(options, indentationWalker, cancellationToken),
                BlockSyntax block
                    => block.WillBlockBeMultiline(options, cancellationToken),
                InvocationExpressionSyntax invocation
                    => invocation.HasMultilineSpan(cancellationToken)
                        || invocation.ArgumentList.WillBeMultiline(options, indentationWalker, cancellationToken),
                ArgumentListSyntax list
                    => list.WillListBeMultiline(options, indentationWalker, cancellationToken),
                ArgumentSyntax argument
                    => argument.HasMultilineSpan(cancellationToken)
                        || argument.Expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                _ => node.HasMultilineSpan(cancellationToken)
            };
    }

    extension(ArgumentListSyntax list)
    {
        /// <summary>
        /// Predicts argument-list chopping: the list already spans lines, an argument will become multiline, or a
        /// nonempty list's line exceeds width in its parent context.
        /// </summary>
        /// <example><c>M(x =&gt; { return x; })</c> returns true; <c>M(1)</c> at default width returns false.</example>
        private bool WillListBeMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            list.HasMultilineSpan(cancellationToken)
            || list.Arguments.Any(argument => argument.WillBeMultiline(options, indentationWalker, cancellationToken))
            || (
                list.Arguments.Count > 0
                && indentationWalker.IsMaxLineLengthExceeded(list, list, options)
            );
    }
}
