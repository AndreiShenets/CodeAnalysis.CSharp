using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

/// <summary>
/// Finds the reduction to the right of a declaration's type that width applies first: the first declarator's value
/// split after <c>=</c>, the arrow clause's move after a return type, or the chop of the parameter list after it. A type's own width reductions are
/// left of it, so they apply only when that reduction does not fit. This is an approved syntax-structure exception:
/// it reads ancestors and that sibling only, and never formats them.
/// </summary>
internal static class FollowingReductionExtensions
{
    extension(SyntaxNode type)
    {
        /// <summary>
        /// Tests whether the reduction right of this type, placed in its enclosing context, leaves the line holding
        /// <paramref name="tokenOnLine"/> fitting: the line through an inline arrow, which moves its value first, then
        /// the line through an inline nonempty parameter list's opener, or the line through the first declarator's
        /// <c>=</c> when its value can split. Equality fits; false without such a reduction. When
        /// <paramref name="joined"/>, the type's breaks will join, so each line is measured as joined from
        /// <paramref name="tokenOnLine"/> through the reduction point.
        /// </summary>
        /// <example>With max_line_length = 40 and statement level 2:
        /// <code><![CDATA[
        /// scoped System.Span<int> first = default;              // true: "        scoped System.Span<int> first =" fits
        /// async Task<int> M() => -await Task.FromResult(1);     // true at declaration level 1: "    async Task<int> M() =>" fits
        /// (int A, int B) M(int value, string t) => default;     // true at declaration level 1: "    (int A, int B) M(" fits
        /// scoped System.Span<int> first;                        // false: no reduction to the right
        /// ]]></code></example>
        internal bool FitsAfterFollowingReduction(
            SyntaxToken tokenOnLine,
            FormattingOptions options,
            CancellationToken cancellationToken,
            bool joined = false
        )
        {
            SyntaxNode root = type.AncestorsAndSelf().Last();

            if (type.GetFollowingExpressionBody() is { } expressionBody
                && SharesLine(expressionBody.ArrowToken)
                && !Exceeds(expressionBody.ArrowToken)
            )
            {
                return true;
            }

            if (type.GetFollowingParameterList() is { Parameters.Count: > 0 } parameters
                && SharesLine(parameters.GetFirstToken())
            )
            {
                return !Exceeds(parameters.GetFirstToken());
            }

            return type.GetFollowingInitializer() is { } initializer
                && (
                    joined
                        ? SharesLine(initializer.EqualsToken)
                            && initializer.FitsAfterJoinedValueSplit(tokenOnLine, options, cancellationToken)
                        : initializer.FitsAfterValueSplit(root, tokenOnLine, options, cancellationToken)
                );

            // Joined, the type's last line holds the reduction point once the type's breaks join.
            bool SharesLine(SyntaxToken token) =>
                (joined ? type.GetLastToken() : tokenOnLine).Span.ConnectsOnTheSameLineWith(
                    token.Span,
                    type.SyntaxTree,
                    cancellationToken
                );

            bool Exceeds(SyntaxToken last) =>
                joined
                    ? tokenOnLine.IsJoinedPrefixMaxLineLengthExceeded(last, options, cancellationToken)
                    : root.IsMaxLineLengthExceeded(options, tokenOnLine, last, cancellationToken);
        }

        /// <summary>
        /// Finds the initializer of the first declarator when this type is the type of a variable declaration,
        /// possibly reached through qualified, alias-qualified, nullable, array, <c>scoped</c> or <c>ref</c>
        /// wrappers. Reads ancestors only.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// Dictionary<string, int> lookup = Create(); // lookup's "= Create()"
        /// scoped System.Span<int> first = default;   // first's "= default", for the scoped type or Span<int>
        /// Tuple<int> value;                          // null: no initializer
        /// ]]></code></example>
        internal EqualsValueClauseSyntax? GetFollowingInitializer()
        {
            SyntaxNode outermost = type.GetOutermostTypeWrapper();

            return outermost.Parent is VariableDeclarationSyntax declaration && declaration.Type == outermost
                ? declaration.Variables.FirstOrDefault()?.Initializer
                : null;
        }

        /// <summary>
        /// Finds the parameter list of the declaration or lambda whose return type is this type, an indexer's bracket
        /// list included, possibly reached through qualified, alias-qualified, nullable, array or <c>ref</c>
        /// wrappers. Reads ancestors only.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// Task<int> MAsync(string value)            // the method's (string value)
        /// (int A, int B)? N(int value)              // the method's (int value), for the tuple
        /// Dictionary<string, int> this[int i]       // the indexer's [int i]
        /// System.Tuple<int> value;                  // null: not a return type
        /// ]]></code></example>
        internal BaseParameterListSyntax? GetFollowingParameterList()
        {
            SyntaxNode outermost = type.GetOutermostTypeWrapper();

            return outermost.Parent switch
            {
                MethodDeclarationSyntax method when method.ReturnType == outermost => method.ParameterList,
                LocalFunctionStatementSyntax function when function.ReturnType == outermost => function.ParameterList,
                DelegateDeclarationSyntax declaration when declaration.ReturnType == outermost => declaration.ParameterList,
                OperatorDeclarationSyntax declaration when declaration.ReturnType == outermost => declaration.ParameterList,
                ConversionOperatorDeclarationSyntax declaration when declaration.Type == outermost
                    => declaration.ParameterList,
                IndexerDeclarationSyntax indexer when indexer.Type == outermost => indexer.ParameterList,
                ParenthesizedLambdaExpressionSyntax lambda when lambda.ReturnType == outermost => lambda.ParameterList,
                _ => null
            };
        }

        /// <summary>
        /// Finds the arrow clause of the declaration whose return type is this type, possibly reached through
        /// qualified, alias-qualified, nullable, array or <c>ref</c> wrappers. Reads ancestors only.
        /// </summary>
        /// <example>
        /// <code><![CDATA[
        /// Task<int> M() => Compute();               // the method's "=> Compute()"
        /// Task<int> M() { return Compute(); }       // null: a block body
        /// ]]></code></example>
        internal ArrowExpressionClauseSyntax? GetFollowingExpressionBody()
        {
            SyntaxNode outermost = type.GetOutermostTypeWrapper();

            return outermost.Parent switch
            {
                MethodDeclarationSyntax method when method.ReturnType == outermost => method.ExpressionBody,
                LocalFunctionStatementSyntax function when function.ReturnType == outermost => function.ExpressionBody,
                OperatorDeclarationSyntax declaration when declaration.ReturnType == outermost => declaration.ExpressionBody,
                ConversionOperatorDeclarationSyntax declaration when declaration.Type == outermost
                    => declaration.ExpressionBody,
                IndexerDeclarationSyntax indexer when indexer.Type == outermost => indexer.ExpressionBody,
                _ => null
            };
        }

        /// <summary>
        /// Climbs from this type through the names, wrappers, and nested type containers that keep it inside the
        /// declaration's type: either part of a qualified name, an alias-qualified name, a nullable, array or
        /// pointer element, a <c>scoped</c> or <c>ref</c> type, a type argument, a tuple element, or a function
        /// pointer parameter.
        /// </summary>
        /// <example>For <c>Span&lt;int&gt;</c> in <c>scoped System.Span&lt;int&gt;</c>: the scoped type. For
        /// <c>Outer&lt;string, int&gt;</c> in <c>Outer&lt;string, int&gt;.Inner</c>: the qualified name. For
        /// <c>(int A, int B)</c> in <c>IEnumerable&lt;(int A, int B)&gt;?</c>: the nullable type.</example>
        private SyntaxNode GetOutermostTypeWrapper()
        {
            SyntaxNode current = type;

            while (current.Parent is { } parent
                && parent switch
                {
                    QualifiedNameSyntax => true,
                    AliasQualifiedNameSyntax aliased => aliased.Name == current,
                    GenericNameSyntax generic => generic.TypeArgumentList == current,
                    TypeArgumentListSyntax => true,
                    TupleElementSyntax element => element.Type == current,
                    TupleTypeSyntax => true,
                    FunctionPointerParameterSyntax parameter => parameter.Type == current,
                    FunctionPointerParameterListSyntax => true,
                    FunctionPointerTypeSyntax functionPointer => functionPointer.ParameterList == current,
                    NullableTypeSyntax nullable => nullable.ElementType == current,
                    ArrayTypeSyntax array => array.ElementType == current,
                    PointerTypeSyntax pointer => pointer.ElementType == current,
                    ScopedTypeSyntax scoped => scoped.Type == current,
                    RefTypeSyntax refType => refType.Type == current,
                    _ => false
                }
            )
            {
                current = parent;
            }

            return current;
        }
    }
}
