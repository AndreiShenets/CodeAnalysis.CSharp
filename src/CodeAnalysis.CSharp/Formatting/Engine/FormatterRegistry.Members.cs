using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

internal static partial class FormatterRegistry
{
    static partial void RegisterMembers(List<(ISyntaxFormatter Formatter, SyntaxKind[] Kinds)> registrations)
    {
        registrations.Add(
            (
                MethodDeclarationFormatter.Instance,
                [SyntaxKind.MethodDeclaration]
            )
        );

        registrations.Add(
            (
                ConstructorDeclarationFormatter.Instance,
                [SyntaxKind.ConstructorDeclaration]
            )
        );

        registrations.Add(
            (
                ConstructorInitializerFormatter.Instance,
                [
                    SyntaxKind.BaseConstructorInitializer,
                    SyntaxKind.ThisConstructorInitializer
                ]
            )
        );

        registrations.Add(
            (
                DestructorDeclarationFormatter.Instance,
                [SyntaxKind.DestructorDeclaration]
            )
        );

        registrations.Add(
            (
                OperatorDeclarationFormatter.Instance,
                [SyntaxKind.OperatorDeclaration]
            )
        );

        registrations.Add(
            (
                ConversionOperatorDeclarationFormatter.Instance,
                [SyntaxKind.ConversionOperatorDeclaration]
            )
        );

        registrations.Add(
            (
                PropertyDeclarationFormatter.Instance,
                [SyntaxKind.PropertyDeclaration]
            )
        );

        registrations.Add(
            (
                IndexerDeclarationFormatter.Instance,
                [SyntaxKind.IndexerDeclaration]
            )
        );

        registrations.Add(
            (
                EventDeclarationFormatter.Instance,
                [SyntaxKind.EventDeclaration]
            )
        );

        registrations.Add(
            (
                EventFieldDeclarationFormatter.Instance,
                [SyntaxKind.EventFieldDeclaration]
            )
        );

        registrations.Add(
            (
                FieldDeclarationFormatter.Instance,
                [SyntaxKind.FieldDeclaration]
            )
        );

        registrations.Add(
            (
                AccessorListFormatter.Instance,
                [SyntaxKind.AccessorList]
            )
        );

        registrations.Add(
            (
                AccessorDeclarationFormatter.Instance,
                [
                    SyntaxKind.GetAccessorDeclaration,
                    SyntaxKind.SetAccessorDeclaration,
                    SyntaxKind.InitAccessorDeclaration,
                    SyntaxKind.AddAccessorDeclaration,
                    SyntaxKind.RemoveAccessorDeclaration,
                    SyntaxKind.UnknownAccessorDeclaration
                ]
            )
        );

        registrations.Add(
            (
                ArrowExpressionClauseFormatter.Instance,
                [SyntaxKind.ArrowExpressionClause]
            )
        );

        registrations.Add(
            (
                ExplicitInterfaceSpecifierFormatter.Instance,
                [SyntaxKind.ExplicitInterfaceSpecifier]
            )
        );
    }
}
