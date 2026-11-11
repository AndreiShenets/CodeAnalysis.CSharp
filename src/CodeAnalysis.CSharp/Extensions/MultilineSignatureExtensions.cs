using System.Threading;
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
