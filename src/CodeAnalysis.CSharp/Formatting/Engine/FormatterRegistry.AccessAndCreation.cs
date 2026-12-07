using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

internal static partial class FormatterRegistry
{
    static partial void RegisterAccessAndCreation(List<(ISyntaxFormatter Formatter, SyntaxKind[] Kinds)> registrations)
    {
        registrations.Add(
            (
                InvocationExpressionFormatter.Instance,
                [SyntaxKind.InvocationExpression]
            )
        );

        registrations.Add(
            (
                ArgumentListFormatter.Instance,
                [SyntaxKind.ArgumentList]
            )
        );

        registrations.Add(
            (
                ArgumentFormatter.Instance,
                [SyntaxKind.Argument]
            )
        );

        registrations.Add(
            (
                BracketedArgumentListFormatter.Instance,
                [SyntaxKind.BracketedArgumentList]
            )
        );

        registrations.Add(
            (
                NameColonFormatter.Instance,
                [SyntaxKind.NameColon]
            )
        );

        registrations.Add(
            (
                NameEqualsFormatter.Instance,
                [SyntaxKind.NameEquals]
            )
        );

        registrations.Add(
            (
                ExpressionColonFormatter.Instance,
                [SyntaxKind.ExpressionColon]
            )
        );

        registrations.Add(
            (
                MemberAccessExpressionFormatter.Instance,
                [
                    SyntaxKind.SimpleMemberAccessExpression,
                    SyntaxKind.PointerMemberAccessExpression
                ]
            )
        );

        registrations.Add(
            (
                ConditionalAccessExpressionFormatter.Instance,
                [SyntaxKind.ConditionalAccessExpression]
            )
        );

        registrations.Add(
            (
                MemberBindingExpressionFormatter.Instance,
                [SyntaxKind.MemberBindingExpression]
            )
        );

        registrations.Add(
            (
                ElementAccessExpressionFormatter.Instance,
                [SyntaxKind.ElementAccessExpression]
            )
        );

        registrations.Add(
            (
                ObjectCreationExpressionFormatter.Instance,
                [SyntaxKind.ObjectCreationExpression]
            )
        );

        registrations.Add(
            (
                ImplicitObjectCreationExpressionFormatter.Instance,
                [SyntaxKind.ImplicitObjectCreationExpression]
            )
        );

        registrations.Add(
            (
                ArrayCreationExpressionFormatter.Instance,
                [SyntaxKind.ArrayCreationExpression]
            )
        );

        registrations.Add(
            (
                ImplicitArrayCreationExpressionFormatter.Instance,
                [SyntaxKind.ImplicitArrayCreationExpression]
            )
        );

        registrations.Add(
            (
                StackAllocArrayCreationExpressionFormatter.Instance,
                [SyntaxKind.StackAllocArrayCreationExpression]
            )
        );

        registrations.Add(
            (
                ImplicitStackAllocArrayCreationExpressionFormatter.Instance,
                [
                    SyntaxKind.ImplicitStackAllocArrayCreationExpression
                ]
            )
        );

        registrations.Add(
            (
                AnonymousObjectCreationExpressionFormatter.Instance,
                [SyntaxKind.AnonymousObjectCreationExpression]
            )
        );

        registrations.Add(
            (
                AnonymousObjectMemberDeclaratorFormatter.Instance,
                [SyntaxKind.AnonymousObjectMemberDeclarator]
            )
        );

        registrations.Add(
            (
                InitializerExpressionFormatter.Instance,
                [
                    SyntaxKind.ObjectInitializerExpression,
                    SyntaxKind.CollectionInitializerExpression,
                    SyntaxKind.ArrayInitializerExpression,
                    SyntaxKind.ComplexElementInitializerExpression,
                    SyntaxKind.WithInitializerExpression
                ]
            )
        );

        registrations.Add(
            (
                CollectionExpressionFormatter.Instance,
                [SyntaxKind.CollectionExpression]
            )
        );

        registrations.Add(
            (
                SpreadElementFormatter.Instance,
                [SyntaxKind.SpreadElement]
            )
        );

        registrations.Add(
            (
                WithExpressionFormatter.Instance,
                [SyntaxKind.WithExpression]
            )
        );

#if ROSLYN_5_12_OR_GREATER

        registrations.Add(
            (
                WithElementFormatter.Instance,
                [SyntaxKind.WithElement]
            )
        );

#endif

        registrations.Add(
            (
                TupleExpressionFormatter.Instance,
                [SyntaxKind.TupleExpression]
            )
        );

        registrations.Add(
            (
                ParenthesizedVariableDesignationFormatter.Instance,
                [SyntaxKind.ParenthesizedVariableDesignation]
            )
        );

        registrations.Add(
            (
                DeclarationExpressionFormatter.Instance,
                [SyntaxKind.DeclarationExpression]
            )
        );

        registrations.Add(
            (
                ParameterListFormatter.Instance,
                [SyntaxKind.ParameterList]
            )
        );

        registrations.Add(
            (
                BracketedParameterListFormatter.Instance,
                [SyntaxKind.BracketedParameterList]
            )
        );

        registrations.Add(
            (
                ParameterFormatter.Instance,
                [SyntaxKind.Parameter]
            )
        );

        registrations.Add(
            (
                EqualsValueClauseFormatter.Instance,
                [SyntaxKind.EqualsValueClause]
            )
        );

        registrations.Add(
            (
                VariableDeclarationFormatter.Instance,
                [SyntaxKind.VariableDeclaration]
            )
        );

        registrations.Add(
            (
                VariableDeclaratorFormatter.Instance,
                [SyntaxKind.VariableDeclarator]
            )
        );
    }
}
