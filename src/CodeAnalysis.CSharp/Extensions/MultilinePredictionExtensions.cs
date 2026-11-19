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
                    => lambda.WillBeMultiline(options, indentationWalker, cancellationToken),
                SimpleLambdaExpressionSyntax lambda
                    => lambda.WillBeMultiline(options, indentationWalker, cancellationToken),
                AnonymousMethodExpressionSyntax method
                    => method.WillBeMultiline(options, indentationWalker, cancellationToken),
                BlockSyntax block
                    => block.WillBeMultiline(options, cancellationToken),
                InvocationExpressionSyntax invocation
                    => invocation.WillBeMultiline(options, indentationWalker, cancellationToken),
                MemberAccessExpressionSyntax access
                    => access.WillBeMultiline(options, indentationWalker, cancellationToken),
                ConditionalAccessExpressionSyntax access
                    => access.WillBeMultiline(options, indentationWalker, cancellationToken),
                ElementAccessExpressionSyntax access
                    => access.WillBeMultiline(options, indentationWalker, cancellationToken),
                // An element binding is an invisible wrapper: its bracket list answers for it.
                ElementBindingExpressionSyntax binding
                    => binding.ArgumentList.WillBeMultiline(options, indentationWalker, cancellationToken),
                BracketedArgumentListSyntax list
                    => list.WillBeMultiline(options, indentationWalker, cancellationToken),
                ArgumentListSyntax list
                    => list.WillBeMultiline(options, indentationWalker, cancellationToken),
                ArgumentSyntax argument
                    => argument.WillBeMultiline(options, indentationWalker, cancellationToken),
                BinaryExpressionSyntax binary
                    => binary.WillBeMultiline(options, indentationWalker, cancellationToken),
                ParenthesizedExpressionSyntax parentheses
                    => parentheses.WillBeMultiline(options, indentationWalker, cancellationToken),
                ConditionalExpressionSyntax conditional
                    => conditional.WillBeMultiline(options, indentationWalker, cancellationToken),
                AwaitExpressionSyntax awaitExpression
                    => awaitExpression.WillBeMultiline(options, indentationWalker, cancellationToken),
                NameEqualsSyntax nameEquals
                    => nameEquals.WillBeMultiline(cancellationToken),
                ObjectCreationExpressionSyntax creation
                    => creation.WillBeMultiline(options, indentationWalker, cancellationToken),
                ImplicitObjectCreationExpressionSyntax creation
                    => creation.WillBeMultiline(options, indentationWalker, cancellationToken),
                AnonymousObjectCreationExpressionSyntax creation
                    => creation.WillBeMultiline(options, indentationWalker, cancellationToken),
                AnonymousObjectMemberDeclaratorSyntax member
                    => member.WillBeMultiline(options, indentationWalker, cancellationToken),
                ArrayCreationExpressionSyntax creation
                    => creation.WillBeMultiline(options, indentationWalker, cancellationToken),
                ImplicitArrayCreationExpressionSyntax creation
                    => creation.WillBeMultiline(options, indentationWalker, cancellationToken),
                StackAllocArrayCreationExpressionSyntax creation
                    => creation.WillBeMultiline(options, indentationWalker, cancellationToken),
                ImplicitStackAllocArrayCreationExpressionSyntax creation
                    => creation.WillBeMultiline(options, indentationWalker, cancellationToken),
                WithExpressionSyntax with
                    => with.WillBeMultiline(options, indentationWalker, cancellationToken),
                InitializerExpressionSyntax initializer
                    => initializer.WillBeMultiline(options, indentationWalker, cancellationToken),
                CollectionExpressionSyntax collection
                    => collection.WillBeMultiline(options, indentationWalker, cancellationToken),
                TupleExpressionSyntax tuple
                    => tuple.WillBeMultiline(options, indentationWalker, cancellationToken),
                ParenthesizedVariableDesignationSyntax designation
                    => designation.WillBeMultiline(options, cancellationToken),
                // An expression element is an invisible wrapper: its expression answers for it.
                ExpressionElementSyntax element
                    => element.Expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                SpreadElementSyntax spread
                    => spread.WillBeMultiline(options, indentationWalker, cancellationToken),
                QualifiedNameSyntax name
                    => name.WillBeMultiline(options, indentationWalker, cancellationToken),
                AliasQualifiedNameSyntax name
                    => name.WillBeMultiline(options, indentationWalker, cancellationToken),
                GenericNameSyntax name
                    => name.WillBeMultiline(options, indentationWalker, cancellationToken),
                TypeArgumentListSyntax list
                    => list.WillBeMultiline(options, indentationWalker, cancellationToken),
                SwitchExpressionSyntax switchExpression
                    => switchExpression.WillBeMultiline(options, indentationWalker, cancellationToken),
                SwitchExpressionArmSyntax arm
                    => arm.WillBeMultiline(options, indentationWalker, cancellationToken),
                WhenClauseSyntax whenClause
                    => whenClause.WillBeMultiline(options, indentationWalker, cancellationToken),
                IsPatternExpressionSyntax isPattern
                    => isPattern.WillBeMultiline(options, indentationWalker, cancellationToken),
                RecursivePatternSyntax pattern
                    => pattern.WillBeMultiline(options, indentationWalker, cancellationToken),
                PropertyPatternClauseSyntax clause
                    => clause.WillBeMultiline(options, indentationWalker, cancellationToken),
                PositionalPatternClauseSyntax clause
                    => clause.WillBeMultiline(options, indentationWalker, cancellationToken),
                ListPatternSyntax pattern
                    => pattern.WillBeMultiline(options, indentationWalker, cancellationToken),
                SubpatternSyntax subpattern
                    => subpattern.WillBeMultiline(options, indentationWalker, cancellationToken),
                BinaryPatternSyntax pattern
                    => pattern.WillBeMultiline(options, indentationWalker, cancellationToken),
                ParenthesizedPatternSyntax pattern
                    => pattern.WillBeMultiline(options, indentationWalker, cancellationToken),
                QueryExpressionSyntax query
                    => query.WillBeMultiline(options, indentationWalker, cancellationToken),
                QueryBodySyntax body
                    => body.WillBeMultiline(options, indentationWalker, cancellationToken),
                FromClauseSyntax clause
                    => clause.WillBeMultiline(options, indentationWalker, cancellationToken),
                LetClauseSyntax clause
                    => clause.WillBeMultiline(options, indentationWalker, cancellationToken),
                WhereClauseSyntax clause
                    => clause.WillBeMultiline(options, indentationWalker, cancellationToken),
                OrderByClauseSyntax clause
                    => clause.WillBeMultiline(options, cancellationToken),
                SelectClauseSyntax clause
                    => clause.WillBeMultiline(options, indentationWalker, cancellationToken),
                GroupClauseSyntax clause
                    => clause.WillBeMultiline(options, indentationWalker, cancellationToken),
                // A join always chops, and a continuation always starts its body on a new line.
                JoinClauseSyntax or QueryContinuationSyntax
                    => true,
                // Patterns without layout rules of their own answer from their span or from their operand,
                // designation or constant expression.
                UnaryPatternSyntax pattern
                    => pattern.HasMultilineSpan(cancellationToken)
                    || pattern.Pattern.WillBeMultiline(options, indentationWalker, cancellationToken),
                VarPatternSyntax pattern
                    => pattern.HasMultilineSpan(cancellationToken)
                    || pattern.Designation.WillBeMultiline(options, indentationWalker, cancellationToken),
                ConstantPatternSyntax pattern
                    => pattern.HasMultilineSpan(cancellationToken)
                    || pattern.Expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                RelationalPatternSyntax pattern
                    => pattern.HasMultilineSpan(cancellationToken)
                    || pattern.Expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                _ => node.HasMultilineSpan(cancellationToken)
            };
    }
}
