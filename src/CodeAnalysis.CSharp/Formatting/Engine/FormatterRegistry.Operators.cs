using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

internal static partial class FormatterRegistry
{
    static partial void RegisterOperators(List<(ISyntaxFormatter Formatter, SyntaxKind[] Kinds)> registrations)
    {
        registrations.Add(
            (
                BinaryExpressionFormatter.Instance,
                [
                    SyntaxKind.AddExpression,
                    SyntaxKind.SubtractExpression,
                    SyntaxKind.MultiplyExpression,
                    SyntaxKind.DivideExpression,
                    SyntaxKind.ModuloExpression,
                    SyntaxKind.LeftShiftExpression,
                    SyntaxKind.RightShiftExpression,
                    SyntaxKind.UnsignedRightShiftExpression,
                    SyntaxKind.LogicalOrExpression,
                    SyntaxKind.LogicalAndExpression,
                    SyntaxKind.BitwiseOrExpression,
                    SyntaxKind.BitwiseAndExpression,
                    SyntaxKind.ExclusiveOrExpression,
                    SyntaxKind.EqualsExpression,
                    SyntaxKind.NotEqualsExpression,
                    SyntaxKind.LessThanExpression,
                    SyntaxKind.LessThanOrEqualExpression,
                    SyntaxKind.GreaterThanExpression,
                    SyntaxKind.GreaterThanOrEqualExpression,
                    SyntaxKind.IsExpression,
                    SyntaxKind.AsExpression,
                    SyntaxKind.CoalesceExpression
                ]
            )
        );

        registrations.Add(
            (
                AssignmentExpressionFormatter.Instance,
                [
                    SyntaxKind.SimpleAssignmentExpression,
                    SyntaxKind.AddAssignmentExpression,
                    SyntaxKind.SubtractAssignmentExpression,
                    SyntaxKind.MultiplyAssignmentExpression,
                    SyntaxKind.DivideAssignmentExpression,
                    SyntaxKind.ModuloAssignmentExpression,
                    SyntaxKind.AndAssignmentExpression,
                    SyntaxKind.ExclusiveOrAssignmentExpression,
                    SyntaxKind.OrAssignmentExpression,
                    SyntaxKind.LeftShiftAssignmentExpression,
                    SyntaxKind.RightShiftAssignmentExpression,
                    SyntaxKind.CoalesceAssignmentExpression,
                    SyntaxKind.UnsignedRightShiftAssignmentExpression
                ]
            )
        );

        registrations.Add(
            (
                ConditionalExpressionFormatter.Instance,
                [SyntaxKind.ConditionalExpression]
            )
        );

        registrations.Add(
            (
                CastExpressionFormatter.Instance,
                [SyntaxKind.CastExpression]
            )
        );

        registrations.Add(
            (
                AwaitExpressionFormatter.Instance,
                [SyntaxKind.AwaitExpression]
            )
        );

        registrations.Add(
            (
                ParenthesizedExpressionFormatter.Instance,
                [SyntaxKind.ParenthesizedExpression]
            )
        );

#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.

        registrations.Add(
            (
                UnsafeExpressionFormatter.Instance,
                [SyntaxKind.UnsafeExpression]
            )
        );

#pragma warning restore RSEXPERIMENTAL006

        registrations.Add(
            (
                CheckedExpressionFormatter.Instance,
                [
                    SyntaxKind.CheckedExpression,
                    SyntaxKind.UncheckedExpression
                ]
            )
        );

        registrations.Add(
            (
                SizeOfExpressionFormatter.Instance,
                [SyntaxKind.SizeOfExpression]
            )
        );

        registrations.Add(
            (
                TypeOfExpressionFormatter.Instance,
                [SyntaxKind.TypeOfExpression]
            )
        );

        registrations.Add(
            (
                DefaultExpressionFormatter.Instance,
                [SyntaxKind.DefaultExpression]
            )
        );

        registrations.Add(
            (
                MakeRefExpressionFormatter.Instance,
                [SyntaxKind.MakeRefExpression]
            )
        );

        registrations.Add(
            (
                RefTypeExpressionFormatter.Instance,
                [SyntaxKind.RefTypeExpression]
            )
        );

        registrations.Add(
            (
                RefValueExpressionFormatter.Instance,
                [SyntaxKind.RefValueExpression]
            )
        );

        registrations.Add(
            (
                PrefixUnaryExpressionFormatter.Instance,
                [
                    SyntaxKind.UnaryPlusExpression,
                    SyntaxKind.UnaryMinusExpression,
                    SyntaxKind.BitwiseNotExpression,
                    SyntaxKind.LogicalNotExpression,
                    SyntaxKind.PreIncrementExpression,
                    SyntaxKind.PreDecrementExpression,
                    SyntaxKind.AddressOfExpression,
                    SyntaxKind.PointerIndirectionExpression,
                    SyntaxKind.IndexExpression
                ]
            )
        );

        registrations.Add(
            (
                PostfixUnaryExpressionFormatter.Instance,
                [
                    SyntaxKind.PostIncrementExpression,
                    SyntaxKind.PostDecrementExpression,
                    SyntaxKind.SuppressNullableWarningExpression
                ]
            )
        );

        registrations.Add(
            (
                RangeExpressionFormatter.Instance,
                [SyntaxKind.RangeExpression]
            )
        );

        registrations.Add(
            (
                RefExpressionFormatter.Instance,
                [SyntaxKind.RefExpression]
            )
        );

        registrations.Add(
            (
                ThrowExpressionFormatter.Instance,
                [SyntaxKind.ThrowExpression]
            )
        );

        registrations.Add(
            (
                LiteralExpressionFormatter.Instance,
                [
                    SyntaxKind.StringLiteralExpression,
                    SyntaxKind.Utf8StringLiteralExpression,
                    SyntaxKind.CharacterLiteralExpression,
                    SyntaxKind.NumericLiteralExpression,
                    SyntaxKind.TrueLiteralExpression,
                    SyntaxKind.FalseLiteralExpression,
                    SyntaxKind.NullLiteralExpression,
                    SyntaxKind.DefaultLiteralExpression,
                    SyntaxKind.ArgListExpression
                ]
            )
        );

        registrations.Add(
            (
                InterpolatedStringExpressionFormatter.Instance,
                [SyntaxKind.InterpolatedStringExpression]
            )
        );

        registrations.Add(
            (
                InterpolationFormatter.Instance,
                [SyntaxKind.Interpolation]
            )
        );

        registrations.Add(
            (
                InterpolationAlignmentClauseFormatter.Instance,
                [SyntaxKind.InterpolationAlignmentClause]
            )
        );

        registrations.Add(
            (
                ParenthesizedLambdaExpressionFormatter.Instance,
                [SyntaxKind.ParenthesizedLambdaExpression]
            )
        );

        registrations.Add(
            (
                SimpleLambdaExpressionFormatter.Instance,
                [SyntaxKind.SimpleLambdaExpression]
            )
        );

        registrations.Add(
            (
                AnonymousMethodExpressionFormatter.Instance,
                [SyntaxKind.AnonymousMethodExpression]
            )
        );

        registrations.Add(
            (
                SwitchExpressionFormatter.Instance,
                [SyntaxKind.SwitchExpression]
            )
        );

        registrations.Add(
            (
                SwitchExpressionArmFormatter.Instance,
                [SyntaxKind.SwitchExpressionArm]
            )
        );

        registrations.Add(
            (
                IsPatternExpressionFormatter.Instance,
                [SyntaxKind.IsPatternExpression]
            )
        );
    }
}
