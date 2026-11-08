using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class MultilineSignatureExtensions
{
    extension(SyntaxNode host)
    {
        /// <summary>
        /// Returns a method-like host's parameter list when its signature is multiline: the return type, or the
        /// parameter or bracket list, spans several lines. Separated modifiers and ref/readonly keyword breaks do
        /// not count; an empty list counts as it will be after its own whitespace-only interior join.
        /// Reads only the host's direct return type and list spans; returns null for other hosts.
        /// </summary>
        /// <example><code><![CDATA[
        /// // Returns the list:
        /// int M(
        ///     int value
        /// ) => value;
        /// // Returns the list (multiline return type):
        /// System.Collections.Generic.List<
        ///     int
        /// >
        /// M() => null;
        /// // Returns null (separated modifier only):
        /// public
        ///     int M() => 0;
        /// ]]></code></example>
        internal SyntaxNode? GetMultilineSignatureList(CancellationToken cancellationToken)
        {
            TypeSyntax? returnType = null;
            SyntaxNode? list = null;

            switch (host)
            {
                case MethodDeclarationSyntax method:
                    (returnType, list) = (method.ReturnType, method.ParameterList);
                    break;
                case LocalFunctionStatementSyntax function:
                    (returnType, list) = (function.ReturnType, function.ParameterList);
                    break;
                case ConstructorDeclarationSyntax constructor:
                    list = constructor.ParameterList;
                    break;
                case OperatorDeclarationSyntax @operator:
                    (returnType, list) = (@operator.ReturnType, @operator.ParameterList);
                    break;
                case ConversionOperatorDeclarationSyntax conversion:
                    (returnType, list) = (conversion.Type, conversion.ParameterList);
                    break;
                case IndexerDeclarationSyntax indexer:
                    (returnType, list) = (indexer.Type, indexer.ParameterList);
                    break;
                case ParenthesizedLambdaExpressionSyntax lambda:
                    (returnType, list) = (lambda.ReturnType, lambda.ParameterList);
                    break;
            }

            if (list is null)
            {
                return null;
            }

            bool multilineList =
                list is ParameterListSyntax parameterList
                    ? !parameterList.IsSingleLineAfterEmptyJoin(cancellationToken)
                    : list.Span.IsMultiline(host.SyntaxTree, cancellationToken);

            bool multilineType = returnType.IsMultilineReturnType(cancellationToken);

            return multilineList || multilineType ? list : null;
        }
    }
}
