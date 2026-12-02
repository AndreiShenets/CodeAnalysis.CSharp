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
        /// dispatcher; other syntax answers from its current span or its direct children's predictions.
        /// Read-only: nothing is registered or applied.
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
                MemberBindingExpressionSyntax binding
                    => binding.WillBeMultiline(options, indentationWalker, cancellationToken),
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
#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.
                UnsafeExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
#pragma warning restore RSEXPERIMENTAL006
                CheckedExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                SizeOfExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                TypeOfExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                DefaultExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                MakeRefExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                RefTypeExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                RefValueExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                InterpolationSyntax interpolation
                    => interpolation.WillBeMultiline(options, indentationWalker, cancellationToken),
                ConditionalExpressionSyntax conditional
                    => conditional.WillBeMultiline(options, indentationWalker, cancellationToken),
                AssignmentExpressionSyntax assignment
                    => assignment.WillBeMultiline(options, indentationWalker, cancellationToken),
                EqualsValueClauseSyntax clause
                    => clause.WillBeMultiline(options, indentationWalker, cancellationToken),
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
#if ROSLYN_5_12_OR_GREATER
                WithElementSyntax withElement
                    => withElement.WillBeMultiline(options, indentationWalker, cancellationToken),
#endif
                QualifiedNameSyntax name
                    => name.WillBeMultiline(options, indentationWalker, cancellationToken),
                AliasQualifiedNameSyntax name
                    => name.WillBeMultiline(options, indentationWalker, cancellationToken),
                GenericNameSyntax name
                    => name.WillBeMultiline(options, indentationWalker, cancellationToken),
                TypeArgumentListSyntax list
                    => list.WillBeMultiline(options, indentationWalker, cancellationToken),
                ParameterListSyntax list
                    => list.WillBeMultiline(options, indentationWalker, cancellationToken),
                // These statements join a whitespace-only break before their ; and keep their other breaks.
                ExpressionStatementSyntax statement
                    => statement.WillBeMultilineWithJoinedTerminator(
                        statement.SemicolonToken,
                        options,
                        indentationWalker,
                        cancellationToken
                    ),
                ReturnStatementSyntax statement
                    => statement.WillBeMultilineWithJoinedTerminator(
                        statement.SemicolonToken,
                        options,
                        indentationWalker,
                        cancellationToken
                    ),
                ThrowStatementSyntax statement
                    => statement.WillBeMultilineWithJoinedTerminator(
                        statement.SemicolonToken,
                        options,
                        indentationWalker,
                        cancellationToken
                    ),
                BreakStatementSyntax statement
                    => statement.WillBeMultilineWithJoinedTerminator(
                        statement.SemicolonToken,
                        options,
                        indentationWalker,
                        cancellationToken
                    ),
                ContinueStatementSyntax statement
                    => statement.WillBeMultilineWithJoinedTerminator(
                        statement.SemicolonToken,
                        options,
                        indentationWalker,
                        cancellationToken
                    ),
                GotoStatementSyntax statement
                    => statement.WillBeMultilineWithJoinedTerminator(
                        statement.SemicolonToken,
                        options,
                        indentationWalker,
                        cancellationToken
                    ),
                YieldStatementSyntax statement
                    => statement.WillBeMultilineWithJoinedTerminator(
                        statement.SemicolonToken,
                        options,
                        indentationWalker,
                        cancellationToken
                    ),
                ParameterSyntax parameter
                    => parameter.WillBeMultiline(options, indentationWalker, cancellationToken),
                TupleTypeSyntax type
                    => type.WillBeMultiline(options, indentationWalker, cancellationToken),
                TupleElementSyntax element
                    => element.WillBeMultiline(options, indentationWalker, cancellationToken),
                FunctionPointerTypeSyntax type
                    => type.WillBeMultiline(options, indentationWalker, cancellationToken),
                FunctionPointerCallingConventionSyntax convention
                    => convention.WillBeMultiline(options, indentationWalker, cancellationToken),
                FunctionPointerUnmanagedCallingConventionListSyntax list
                    => list.WillBeMultiline(options, indentationWalker, cancellationToken),
                FunctionPointerParameterListSyntax list
                    => list.WillBeMultiline(options, indentationWalker, cancellationToken),
                FunctionPointerParameterSyntax parameter
                    => parameter.WillBeMultiline(options, indentationWalker, cancellationToken),
                ArrayTypeSyntax type
                    => type.WillBeMultiline(options, indentationWalker, cancellationToken),
                ArrayRankSpecifierSyntax rank
                    => rank.WillBeMultiline(options, indentationWalker, cancellationToken),
                PointerTypeSyntax type
                    => type.WillBeMultiline(options, indentationWalker, cancellationToken),
                NullableTypeSyntax type
                    => type.WillBeMultiline(options, indentationWalker, cancellationToken),
                ClassOrStructConstraintSyntax constraint
                    => constraint.WillBeMultiline(cancellationToken),
                ConstructorConstraintSyntax constraint
                    => constraint.WillBeMultiline(cancellationToken),
                AllowsConstraintClauseSyntax constraint
                    => constraint.WillBeMultiline(cancellationToken),
                RefStructConstraintSyntax constraint
                    => constraint.WillBeMultiline(cancellationToken),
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
                    => clause.WillBeMultiline(options, indentationWalker, cancellationToken),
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
                    => pattern.WillBeMultiline(options, indentationWalker, cancellationToken),
                VarPatternSyntax pattern
                    => pattern.WillBeMultiline(options, indentationWalker, cancellationToken),
                ConstantPatternSyntax pattern
                    => pattern.Expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                RelationalPatternSyntax pattern
                    => pattern.WillBeMultiline(options, indentationWalker, cancellationToken),
                DeclarationPatternSyntax pattern
                    => pattern.WillBeMultiline(options, indentationWalker, cancellationToken),
                SlicePatternSyntax pattern
                    => pattern.WillBeMultiline(options, indentationWalker, cancellationToken),
                PrefixUnaryExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                PostfixUnaryExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                CastExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                RefExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                RangeExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                DeclarationExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                ThrowExpressionSyntax expression
                    => expression.WillBeMultiline(options, indentationWalker, cancellationToken),
                NameColonSyntax nameColon
                    => nameColon.WillBeMultiline(cancellationToken),
                ExpressionColonSyntax expressionColon
                    => expressionColon.WillBeMultiline(cancellationToken),
                AttributeTargetSpecifierSyntax target
                    => target.WillBeMultiline(cancellationToken),
                AttributeSyntax attribute
                    => attribute.WillBeMultiline(options, indentationWalker, cancellationToken),
                AttributeArgumentListSyntax list
                    => list.WillBeMultiline(options, indentationWalker, cancellationToken),
                AttributeArgumentSyntax argument
                    => argument.WillBeMultiline(options, indentationWalker, cancellationToken),
                AccessorDeclarationSyntax accessor
                    => accessor.WillBeMultiline(options, indentationWalker, cancellationToken),
                // A label always ends its line, so a labeled statement is always multiline.
                LabeledStatementSyntax
                    => true,
                // Several declarators always chop, one per line after the first.
                VariableDeclarationSyntax { Variables.Count: > 1 }
                    => true,
                // Syntax without layout rules of its own keeps its own breaks and multiline tokens, and any direct
                // child that will be multiline makes it multiline, as for a cast or ! over an expanding chain. A
                // break inside a child that the child's owner will join does not count.
                _ => node.IsMultilineByDirectParts(options, indentationWalker, cancellationToken)
                    || node.ChildTokens().Any(token => token.Span.IsMultiline(node.SyntaxTree, cancellationToken))
            };

        /// <summary>
        /// Predicts that this node spans lines now only through breaks its owners will join, so an enclosing owner
        /// measures its line as joined. Asked without a maximum width: the node's own width reductions apply later,
        /// at the position the enclosing owner gives it. Call on the original node; read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// !
        ///     F(a + 1, b + 2)   // true: the unary break joins
        /// F(a,
        ///     b)                // false: the list stays multiline
        /// F(a, b)               // false: already one line
        /// </code></example>
        internal bool WillJoinToOneLine(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasMultilineSpan(cancellationToken)
            && !node.WillBeMultiline(options.WithoutLineLimit(), indentationWalker, cancellationToken);

        /// <summary>
        /// Decides whether a delimited comma list is authored multiline: a break remains after its entries' own
        /// formatting, either at an owned boundary (opener / entry, entry / comma, comma / entry, entry / closer)
        /// or inside an entry that will be multiline. A break inside an entry that its owner will join does not
        /// count. Call on the original list; read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// M(int
        ///     [,] values)   // false: the entry's rank break joins
        /// M(int first,
        ///     int second)   // true: the comma / entry break is owned
        /// M(() =>
        /// {
        /// })                // true: the entry stays multiline
        /// </code></example>
        internal bool IsAuthoredMultiline(
            SyntaxToken opener,
            SyntaxNodeOrTokenList entriesAndSeparators,
            SyntaxToken closer,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken previous = opener;

            foreach (SyntaxNodeOrToken child in entriesAndSeparators)
            {
                cancellationToken.ThrowIfCancellationRequested();

                SyntaxToken first =
                    child.IsNode
                        ? child.AsNode()!.GetFirstToken()
                        : child.AsToken();

                if (!previous.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken))
                {
                    return true;
                }

                if (child.IsNode && child.AsNode()!.WillBeMultiline(options, indentationWalker, cancellationToken))
                {
                    return true;
                }

                previous =
                    child.IsNode
                        ? child.AsNode()!.GetLastToken()
                        : child.AsToken();
            }

            return !previous.Span.ConnectsOnTheSameLineWith(closer.Span, node.SyntaxTree, cancellationToken);
        }

        /// <summary>
        /// Tests whether a line break separates two adjacent direct parts of this node, from their tokens alone.
        /// Breaks inside a part do not count, and no part is asked to predict, so it also suits detached
        /// candidates. Read-only.
        /// </summary>
        /// <example><c>x =&gt; !</c> / <c>x</c>: false, since the break is inside the body. <c>x =&gt;</c> /
        /// <c>!x</c>: true.</example>
        internal bool HasBreakBetweenDirectParts(CancellationToken cancellationToken)
        {
            SyntaxToken previous = default;

            foreach (SyntaxNodeOrToken part in node.ChildNodesAndTokens())
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (part.FullSpan.IsEmpty)
                {
                    continue;
                }

                SyntaxToken first =
                    part.IsNode
                        ? part.AsNode()!.GetFirstToken()
                        : part.AsToken();

                if (previous.RawKind != 0
                    && !previous.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                )
                {
                    return true;
                }

                previous =
                    part.IsNode
                        ? part.AsNode()!.GetLastToken()
                        : part.AsToken();
            }

            return false;
        }

        /// <summary>
        /// Predicts whether the direct parts of this node from <paramref name="first"/> through
        /// <paramref name="last"/>, inclusive, will be multiline after their own formatting: a break remains between
        /// two adjacent parts, or a part node will be multiline. A break inside a part that its owner will join does
        /// not count. Call on the original node; read-only.
        /// </summary>
        /// <example>For an enum from <c>enum</c> through <c>}</c>:
        /// <code>
        /// enum E : System
        ///     .Byte { A }       // false: the base type's break joins
        /// enum E
        /// { A }                 // true: the break before { remains
        /// </code></example>
        internal bool WillBeMultilineByDirectParts(
            SyntaxToken first,
            SyntaxToken last,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasBreakBetweenDirectParts(first, last, cancellationToken)
            || node.HasPartThatWillBeMultiline(first, last, options, indentationWalker, cancellationToken);

        /// <summary>
        /// Predicts a statement that joins a whitespace-only break before its <paramref name="terminator"/> and keeps
        /// its other breaks: a break remains between two parts before the terminator, protective trivia keeps the
        /// terminator separated, or a part will be multiline. Call on the original statement; read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// return 1
        ///     ;              // false: the terminator joins
        /// return // keep
        ///     ;              // true: the comment keeps it separated
        /// return
        ///     1;             // true: the statement keeps its keyword/value break
        /// </code></example>
        internal bool WillBeMultilineWithJoinedTerminator(
            SyntaxToken terminator,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            SyntaxNodeOrToken preceding = default;

            foreach (SyntaxNodeOrToken part in node.ChildNodesAndTokens())
            {
                if (part == terminator)
                {
                    break;
                }

                if (!part.FullSpan.IsEmpty)
                {
                    preceding = part;
                }
            }

            return preceding.RawKind != 0
                && (
                    node.HasBreakBetweenDirectParts(node.GetFirstToken(), terminator.GetPreviousToken(), cancellationToken)
                    || preceding.StaysSeparatedFrom(terminator, cancellationToken)
                    || node.HasPartThatWillBeMultiline(
                        node.GetFirstToken(),
                        terminator,
                        options,
                        indentationWalker,
                        cancellationToken
                    )
                );
        }

        /// <summary>
        /// Tests whether a direct child node of this node from <paramref name="first"/> through
        /// <paramref name="last"/>, inclusive, will be multiline after its own formatting. Breaks between the parts
        /// are not read: callers whose own formatting joins or adds them check their own result. Call on the
        /// original node; read-only.
        /// </summary>
        /// <example>For an event from <c>event</c> through its accessor list:
        /// <code>
        /// event System.Action
        ///     &lt;int&gt; E { add { } remove { } }   // false: the type's break joins
        /// event System.Action E { add { return; } remove { } }  // true: the accessor body expands
        /// </code></example>
        internal bool HasPartThatWillBeMultiline(
            SyntaxToken first,
            SyntaxToken last,
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.ChildNodes()
                .Where(part => part.SpanStart >= first.SpanStart && part.Span.End <= last.Span.End)
                .Any(part => part.WillBeMultiline(options, indentationWalker, cancellationToken));

        /// <summary>
        /// Tests whether a break separates two adjacent direct parts of this node between <paramref name="first"/>
        /// and <paramref name="last"/>, inclusive. Breaks inside a part belong to that part's owner, which may join
        /// them, so they do not count. Read-only.
        /// </summary>
        /// <example>For a <c>for</c> header from <c>(</c> through <c>i++</c>:
        /// <code>
        /// for (int i = 0; !
        ///     done; i++)      // false: the break is inside the condition
        /// for (int i = 0;
        ///     !done; i++)     // true
        /// </code></example>
        internal bool HasBreakBetweenDirectParts(SyntaxToken first, SyntaxToken last, CancellationToken cancellationToken)
        {
            SyntaxToken previous = default;

            foreach (SyntaxNodeOrToken part in node.ChildNodesAndTokens())
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (part.FullSpan.IsEmpty || part.SpanStart < first.SpanStart || part.Span.End > last.Span.End)
                {
                    continue;
                }

                SyntaxToken partFirst =
                    part.IsNode
                        ? part.AsNode()!.GetFirstToken()
                        : part.AsToken();

                if (previous.RawKind != 0
                    && !previous.Span.ConnectsOnTheSameLineWith(partFirst.Span, node.SyntaxTree, cancellationToken)
                )
                {
                    return true;
                }

                previous =
                    part.IsNode
                        ? part.AsNode()!.GetLastToken()
                        : part.AsToken();
            }

            return false;
        }

        /// <summary>
        /// Tests whether this entry is multiline now and stays multiline after its own formatting, so a break its
        /// owners will join does not count. An entry that only becomes multiline later is seen as multiline when
        /// its container reconciles after visiting it. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// int a = -
        ///     1;            // false: the unary operand joins
        /// if (a)
        ///     return;       // true
        /// if (a) return;    // false: single-line now; reconciliation sees the chopped body
        /// </code></example>
        internal bool StaysMultiline(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        ) =>
            node.HasMultilineSpan(cancellationToken)
            && node.WillBeMultiline(options, indentationWalker, cancellationToken);

        /// <summary>
        /// Predicts a node from its direct parts: a break remains between two adjacent direct children, or a direct
        /// child node will be multiline after its own formatting. Suits owners whose own boundaries keep authored
        /// breaks, so a break inside a child that the child's owner will join does not count. Read-only.
        /// </summary>
        /// <example>
        /// <code>
        /// new int
        ///     [3]           // false: the type's rank break joins
        /// new int // keep
        ///     [3]           // true: the type stays multiline
        /// new
        ///     int[3]        // true: the creation's own break remains
        /// </code></example>
        internal bool IsMultilineByDirectParts(
            FormattingOptions options,
            StructuralHonestyIndentationWalker indentationWalker,
            CancellationToken cancellationToken
        )
        {
            SyntaxToken previous = default;

            foreach (SyntaxNodeOrToken part in node.ChildNodesAndTokens())
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (part.FullSpan.IsEmpty)
                {
                    continue;
                }

                SyntaxToken first =
                    part.IsNode
                        ? part.AsNode()!.GetFirstToken()
                        : part.AsToken();

                if (previous.RawKind != 0
                    && !previous.Span.ConnectsOnTheSameLineWith(first.Span, node.SyntaxTree, cancellationToken)
                )
                {
                    return true;
                }

                if (part.IsNode && part.AsNode()!.WillBeMultiline(options, indentationWalker, cancellationToken))
                {
                    return true;
                }

                previous =
                    part.IsNode
                        ? part.AsNode()!.GetLastToken()
                        : part.AsToken();
            }

            return false;
        }
    }
}
