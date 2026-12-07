using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class BinaryExpressionSyntaxExtensions
{
    extension(SyntaxKind kind)
    {
        /// <summary>
        /// Groups binary kinds by precedence level, so one unit never mixes levels. <c>&amp;&amp;</c> and
        /// <c>||</c> share a level to keep a boolean condition together; zero marks a non-binary kind.
        /// </summary>
        /// <example>
        /// <c>AddExpression</c> and <c>SubtractExpression</c> share a level, so <c>a + b - c</c> is one unit;
        /// <c>MultiplyExpression</c> is another, so <c>a + b * c</c> is two.
        /// </example>
        private int GetBinaryUnitLevel() =>
            kind switch
            {
                SyntaxKind.MultiplyExpression
                or SyntaxKind.DivideExpression
                or SyntaxKind.ModuloExpression
                    => 1,

                SyntaxKind.AddExpression
                or SyntaxKind.SubtractExpression
                    => 2,

                SyntaxKind.LeftShiftExpression
                or SyntaxKind.RightShiftExpression
                or SyntaxKind.UnsignedRightShiftExpression
                    => 3,

                SyntaxKind.LessThanExpression
                or SyntaxKind.LessThanOrEqualExpression
                or SyntaxKind.GreaterThanExpression
                or SyntaxKind.GreaterThanOrEqualExpression
                or SyntaxKind.IsExpression
                or SyntaxKind.AsExpression
                    => 4,

                SyntaxKind.EqualsExpression
                or SyntaxKind.NotEqualsExpression
                    => 5,

                SyntaxKind.BitwiseAndExpression => 6,
                SyntaxKind.ExclusiveOrExpression => 7,
                SyntaxKind.BitwiseOrExpression => 8,

                SyntaxKind.LogicalAndExpression
                or SyntaxKind.LogicalOrExpression
                    => 9,

                SyntaxKind.CoalesceExpression => 10,
                _ => 0
            };
    }

    extension(BinaryExpressionSyntax node)
    {
        /// <summary>
        /// Tests whether a direct child belongs to this binary's unit: a binary of the same level that is not
        /// wrapped in parentheses or any other node.
        /// </summary>
        /// <example>
        /// For <c>a &amp;&amp; b || c</c> the left operand is in the unit; for <c>a &amp;&amp; (b || c)</c> the
        /// parenthesized right operand is not; for <c>a + b * c</c> the <c>*</c> operand is not.
        /// </example>
        internal bool IsUnitMember(SyntaxNode child) =>
            child is BinaryExpressionSyntax binary
            && binary.Kind().GetBinaryUnitLevel()
                == node.Kind().GetBinaryUnitLevel();
    }
}
