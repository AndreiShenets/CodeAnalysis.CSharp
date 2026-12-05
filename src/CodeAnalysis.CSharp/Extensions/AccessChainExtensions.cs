using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

/// <summary>Syntax queries for access chains; <see cref="AccessChain"/> holds the chain's layout model.</summary>
internal static class AccessChainExtensions
{
    extension(ExpressionSyntax node)
    {
        /// <summary>
        /// Returns the outermost expression of the chain containing a node, following its actual parents.
        /// A node outside any chain is its own root.
        /// </summary>
        /// <example>For <c>items.FilterBy</c> in <c>Use(items.FilterBy(value).OrderBy(value))</c>, returns
        /// <c>items.FilterBy(value).OrderBy(value)</c>; the argument list of <c>Use</c> ends the chain.</example>
        internal ExpressionSyntax GetAccessChainRoot()
        {
            ExpressionSyntax current = node;

            while (current.Parent is ExpressionSyntax parent && parent.IsAccessChainLink(current))
            {
                current = parent;
            }

            return current;
        }

        /// <summary>Builds the model of the chain containing a node.</summary>
        /// <example>For <c>items.FilterBy</c> in <c>items.FilterBy(value).OrderBy(value)</c>, the chain
        /// <c>items.FilterBy(value).OrderBy(value)</c>.</example>
        internal AccessChain GetAccessChain() => AccessChain.Create(node.GetAccessChainRoot());

        /// <summary>
        /// Tests whether an expression is the outermost expression of a chain with at least one member access or
        /// <c>?.</c> hop.
        /// </summary>
        /// <example><c>items.Count</c> and <c>items?.Next</c>: true. <c>items.Count</c> inside
        /// <c>items.Count.ToString()</c>, <c>GetItems()</c> and <c>items[0]</c>: false.</example>
        internal bool IsHopChainRoot()
        {
            if (node.Parent is ExpressionSyntax parent && parent.IsAccessChainLink(node))
            {
                return false;
            }

            // Iterative, so a deep chain cannot overflow the stack.
            Stack<ExpressionSyntax> pending = new();
            pending.Push(node);

            while (pending.Count > 0)
            {
                switch (pending.Pop())
                {
                    case MemberAccessExpressionSyntax:
                        return true;
                    case ConditionalAccessExpressionSyntax access:
                        if (access.GetConditionalBinding() is MemberBindingExpressionSyntax)
                        {
                            return true;
                        }

                        pending.Push(access.Expression);
                        pending.Push(access.WhenNotNull);
                        break;
                    case InvocationExpressionSyntax invocation:
                        pending.Push(invocation.Expression);
                        break;
                    case ElementAccessExpressionSyntax access:
                        pending.Push(access.Expression);
                        break;
                    case PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } postfix:
                        pending.Push(postfix.Operand);
                        break;
                }
            }

            return false;
        }

        /// <summary>
        /// Tests whether a child continues this parent's chain: the receiver side of an access, invocation, element
        /// access or <c>!</c>, or either side of a conditional access.
        /// </summary>
        /// <example><c>items</c> in <c>items.Count</c> and <c>items?.Count</c>: true. The argument in
        /// <c>Use(items)</c>: false.</example>
        internal bool IsAccessChainLink(SyntaxNode child) =>
            node switch
            {
                MemberAccessExpressionSyntax access => access.Expression == child,
                InvocationExpressionSyntax invocation => invocation.Expression == child,
                ElementAccessExpressionSyntax access => access.Expression == child,
                PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } bang
                    => bang.Operand == child,
                ConditionalAccessExpressionSyntax access
                    => access.Expression == child || access.WhenNotNull == child,
                _ => false
            };

        /// <summary>
        /// Counts the chain segments of an expression that invoke something, <c>nameof(...)</c> included.
        /// A non-chain expression has none.
        /// </summary>
        /// <example><c>other.FilterBy(value).OrderBy(value)</c> and <c>other.FilterBy(value).OrderBy(value)!</c>: 2.
        /// <c>other.Settings.OrderBy(value)</c>: 1. <c>nameof(value)</c>: 1.</example>
        internal int CountCallSegments() =>
            node is InvocationExpressionSyntax
                or MemberAccessExpressionSyntax
                or ConditionalAccessExpressionSyntax
                or ElementAccessExpressionSyntax
                or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression }
                ? AccessChain.Create(node).CallSegmentCount
                : 0;
    }

    extension(ConditionalAccessExpressionSyntax node)
    {
        /// <summary>Returns the member or element binding that starts a conditional access's bound part.</summary>
        /// <example>For <c>items?.Next.Value</c>, returns <c>.Next</c>; for <c>items?[0].Value</c>, <c>[0]</c>.</example>
        internal ExpressionSyntax GetConditionalBinding()
        {
            ExpressionSyntax current = node.WhenNotNull;

            while (true)
            {
                switch (current)
                {
                    case InvocationExpressionSyntax invocation:
                        current = invocation.Expression;
                        break;
                    case ElementAccessExpressionSyntax element:
                        current = element.Expression;
                        break;
                    case MemberAccessExpressionSyntax member:
                        current = member.Expression;
                        break;
                    case PostfixUnaryExpressionSyntax postfix:
                        current = postfix.Operand;
                        break;
                    case ConditionalAccessExpressionSyntax conditional:
                        current = conditional.Expression;
                        break;
                    default:
                        return current;
                }
            }
        }
    }

    extension(SyntaxNode block)
    {
        /// <summary>
        /// Returns the chain a block (an argument list or bracketed argument list) is attached to, or null when its
        /// host is not an invocation, element access or element binding.
        /// </summary>
        /// <example>For <c>(value)</c> in <c>Use(items.FilterBy(value))</c>, the chain <c>items.FilterBy(value)</c>;
        /// for <c>[0]</c> in <c>fixed int buffer[4]</c>, null.</example>
        internal AccessChain? GetAttachedAccessChain() =>
            block.Parent is InvocationExpressionSyntax
                or ElementAccessExpressionSyntax
                or ElementBindingExpressionSyntax
                ? ((ExpressionSyntax)block.Parent).GetAccessChain()
                : null;
    }
}
