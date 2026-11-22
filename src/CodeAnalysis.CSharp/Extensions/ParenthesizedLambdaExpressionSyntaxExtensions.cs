using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class ParenthesizedLambdaExpressionSyntaxExtensions
{
    /// <summary>
    /// Header parts are the modifiers, the optional return type and the parameter list. A whitespace-only break
    /// before the list joins after a modifier or return type; the list ends the header.
    /// </summary>
    private static readonly AnonymousFunctionShape<ParenthesizedLambdaExpressionSyntax> Shape =
        new(
            GetHeader: static lambda => GetHeaderParts(lambda),
            GetNameComponent: static lambda => lambda.ParameterList,
            GetWidthParts: static lambda => GetHeaderParts(lambda),
            GetJoinedOpener: static lambda =>
                lambda.Modifiers.Count > 0 || lambda.ReturnType is not null
                    ? lambda.ParameterList.OpenParenToken
                    : default,
            GetParameterList: static lambda => lambda.ParameterList,
            GetReturnType: static lambda => lambda.ReturnType
        );

    extension(ParenthesizedLambdaExpressionSyntax node)
    {
        /// <summary>
        /// Formats the lambda's attribute, header, arrow and body boundaries through the shared anonymous-function
        /// layout. The parent places the lambda; parameter-list, return-type and body interiors keep their owners.
        /// </summary>
        /// <example>At B = 0:
        /// <code><![CDATA[
        /// // Before:
        /// [A] static
        /// int
        ///
        /// (int x) => {
        ///     return x;
        /// }
        /// // After:
        /// [A]
        /// static
        ///     int (int x) =>
        /// {
        ///     return x;
        /// }
        /// ]]></code></example>
        internal (ParenthesizedLambdaExpressionSyntax Node, bool Changed) ReformatLayout(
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

    private static List<SyntaxNodeOrToken> GetHeaderParts(ParenthesizedLambdaExpressionSyntax lambda)
    {
        List<SyntaxNodeOrToken> parts = [.. lambda.Modifiers];

        if (lambda.ReturnType is not null)
        {
            parts.Add(lambda.ReturnType);
        }

        parts.Add(lambda.ParameterList);

        return parts;
    }

    extension(ParenthesizedLambdaExpressionSyntax node)
    {
        /// <summary>
        /// Sets the inline gaps between this parenthesized lambda expression's own parts to the separators of Roslyn's
        /// default C# formatter. Other gaps keep their authored spacing; child interiors belong to their own owners.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Before:
        /// [A] [A]  static  int  (int x)  =>  x
        /// // After:
        /// [A][A] static int (int x) => x
        /// ]]></code></example>
        internal (ParenthesizedLambdaExpressionSyntax Node, bool Changed) NormalizeInlineSpacing() =>
            node.WithOwnedInlineSpacing(node.InlineSeparatorFor);

        /// <summary>
        /// Selects the separator for the gap between two of this parenthesized lambda expression's direct parts;
        /// <see langword="null"/> keeps the authored gap.
        /// </summary>
        internal InlineSeparator? InlineSeparatorFor(SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
            (left, right) switch
            {
                _ when left.Is(node.ParameterList) => InlineSeparator.Space,
                _ when left.Is(node.ArrowToken) => InlineSeparator.Space,
                _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when left.Is(node.ReturnType) => InlineSeparator.Space,
                _ when left.Is(node.AsyncKeyword) => InlineSeparator.Space,
                _ when right.Is(node.ParameterList) => InlineSeparator.Space,
                _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
                _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
                _ => null
            };
    }
}
