using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MultilineSignatureExtensions
{
    extension(SyntaxNode host)
    {
        /// <summary>
        /// Checks whether a method-like host's signature is multiline: the return type, or the parameter or bracket
        /// list, spans several lines. Separated modifiers and ref/readonly keyword breaks do not count; an empty list
        /// counts as it will be after its own whitespace-only interior join. Reads only the host's direct return type
        /// and list spans; other hosts return false.
        /// </summary>
        /// <example><code><![CDATA[
        /// // true (multiline parameter list):
        /// int M(
        ///     int value
        /// ) => value;
        /// // true (multiline return type):
        /// System.Collections.Generic.List<
        ///     int
        /// >
        /// M() => null;
        /// // false (separated modifier only):
        /// public
        ///     int M() => 0;
        /// ]]></code></example>
        internal bool HasMultilineSignature(CancellationToken cancellationToken)
        {
            (TypeSyntax? returnType, SyntaxNode? list) = host.GetSignatureParts();

            if (list is null)
            {
                return false;
            }

            bool multilineList =
                list is ParameterListSyntax parameterList
                    ? !parameterList.IsSingleLineAfterEmptyJoin(cancellationToken)
                    : list.Span.IsMultiline(host.SyntaxTree, cancellationToken);

            return multilineList || returnType.IsMultilineReturnType(cancellationToken);
        }

        /// <summary>
        /// Predicts a method-like host's header before its parts are formatted, without a maximum width: whether a
        /// part from <paramref name="firstHeaderToken"/> through the host's end stays multiline, and whether the
        /// signature's return type or parameter list stays multiline. A break a part's owner will join does not
        /// count, so the host keeps its header together; breaks between the parts are the host's own and are read
        /// on its result. Call on the original host; read-only.
        /// </summary>
        /// <example><code><![CDATA[
        /// int operator +(C a, int
        ///     [] b) => 0;     // neither: the array type's break joins
        /// int M(
        ///     int value
        /// ) => value;          // both: the parameter list stays multiline
        /// ]]></code></example>
        internal HeaderPrediction PredictHeader(
            SyntaxToken firstHeaderToken,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            FormattingOptions unbounded =
                new(uint.MaxValue, options.IndentStyle, options.IndentSize, options.LineEnding);

            return new HeaderPrediction(
                host.HasPartThatWillBeMultiline(
                    firstHeaderToken,
                    host.GetLastToken(),
                    unbounded,
                    indentationWalker,
                    cancellationToken
                ),
                host.SignatureStaysMultiline(options, indentationWalker, cancellationToken)
            );
        }

        /// <summary>
        /// Predicts, without a maximum width, whether a method-like host's return type or parameter list stays
        /// multiline after its own formatting; false for other hosts. Gates <see cref="HasMultilineSignature"/> so
        /// a break the part's owner will join does not count. Call on the original host; read-only.
        /// </summary>
        /// <example><code><![CDATA[
        /// static (int a, int
        ///     [] b) => a       // false: the array type's break joins
        /// (
        ///     int a
        /// ) => a               // true
        /// ]]></code></example>
        internal bool SignatureStaysMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            FormattingOptions unbounded =
                new(uint.MaxValue, options.IndentStyle, options.IndentSize, options.LineEnding);
            (TypeSyntax? returnType, SyntaxNode? list) = host.GetSignatureParts();

            return returnType?.StaysMultiline(unbounded, indentationWalker, cancellationToken) == true
                || list?.StaysMultiline(unbounded, indentationWalker, cancellationToken) == true;
        }

        /// <summary>
        /// Returns a method-like host's parameter list, or an indexer's bracket list; null for other hosts.
        /// </summary>
        /// <example><c>int M(int value) =&gt; value;</c> returns <c>(int value)</c>;
        /// <c>int this[int i] =&gt; i;</c> returns <c>[int i]</c>.</example>
        internal SyntaxNode? GetSignatureList() => host.GetSignatureParts().List;

        /// <summary>
        /// Returns a method-like host's return type (null for constructors) and its parameter or bracket list;
        /// both null for other hosts.
        /// </summary>
        /// <example><c>int M(int value)</c> returns <c>(int, (int value))</c>;
        /// <c>C(int value)</c> returns <c>(null, (int value))</c>.</example>
        private (TypeSyntax? ReturnType, SyntaxNode? List) GetSignatureParts() =>
            host switch
            {
                MethodDeclarationSyntax method => (method.ReturnType, method.ParameterList),
                LocalFunctionStatementSyntax function => (function.ReturnType, function.ParameterList),
                ConstructorDeclarationSyntax constructor => (null, constructor.ParameterList),
                OperatorDeclarationSyntax @operator => (@operator.ReturnType, @operator.ParameterList),
                ConversionOperatorDeclarationSyntax conversion => (conversion.Type, conversion.ParameterList),
                IndexerDeclarationSyntax indexer => (indexer.Type, indexer.ParameterList),
                ParenthesizedLambdaExpressionSyntax lambda => (lambda.ReturnType, lambda.ParameterList),
                _ => (null, null)
            };
    }
}

/// <summary>
/// Multiline predictions read on an original method-like host before its parts are formatted: a part from the
/// first header token through the host's end, and the signature's return type or parameter list.
/// </summary>
/// <example><c>int this[int
///     [] i] =&gt; 0;</c> predicts neither: the array type's break joins.</example>
internal readonly record struct HeaderPrediction(bool HeaderPartStaysMultiline, bool SignatureStaysMultiline);
