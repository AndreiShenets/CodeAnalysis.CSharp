using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

internal static partial class FormatterRegistry
{
    static partial void RegisterDeclarations(List<(ISyntaxFormatter Formatter, SyntaxKind[] Kinds)> registrations)
    {
        registrations.Add(
            (
                CompilationUnitFormatter.Instance,
                [SyntaxKind.CompilationUnit]
            )
        );

        registrations.Add(
            (
                NamespaceDeclarationFormatter.Instance,
                [SyntaxKind.NamespaceDeclaration]
            )
        );

        registrations.Add(
            (
                FileScopedNamespaceDeclarationFormatter.Instance,
                [SyntaxKind.FileScopedNamespaceDeclaration]
            )
        );

        registrations.Add(
            (
                UsingDirectiveFormatter.Instance,
                [SyntaxKind.UsingDirective]
            )
        );

        registrations.Add(
            (
                ExternAliasDirectiveFormatter.Instance,
                [SyntaxKind.ExternAliasDirective]
            )
        );

        registrations.Add(
            (
                ClassDeclarationFormatter.Instance,
                [SyntaxKind.ClassDeclaration]
            )
        );

        registrations.Add(
            (
                StructDeclarationFormatter.Instance,
                [SyntaxKind.StructDeclaration]
            )
        );

        registrations.Add(
            (
                InterfaceDeclarationFormatter.Instance,
                [SyntaxKind.InterfaceDeclaration]
            )
        );

        registrations.Add(
            (
                RecordDeclarationFormatter.Instance,
                [
                    SyntaxKind.RecordDeclaration,
                    SyntaxKind.RecordStructDeclaration
                ]
            )
        );

        registrations.Add(
            (
                EnumDeclarationFormatter.Instance,
                [SyntaxKind.EnumDeclaration]
            )
        );

        registrations.Add(
            (
                EnumMemberDeclarationFormatter.Instance,
                [SyntaxKind.EnumMemberDeclaration]
            )
        );

        registrations.Add(
            (
                DelegateDeclarationFormatter.Instance,
                [SyntaxKind.DelegateDeclaration]
            )
        );

        registrations.Add(
            (
                ExtensionBlockDeclarationFormatter.Instance,
                [SyntaxKind.ExtensionBlockDeclaration]
            )
        );

#if ROSLYN_5_12_OR_GREATER

        registrations.Add(
            (
                UnionDeclarationFormatter.Instance,
                [SyntaxKind.UnionDeclaration]
            )
        );

#endif

        registrations.Add(
            (
                BaseListFormatter.Instance,
                [SyntaxKind.BaseList]
            )
        );

        registrations.Add(
            (
                PrimaryConstructorBaseTypeFormatter.Instance,
                [SyntaxKind.PrimaryConstructorBaseType]
            )
        );

        registrations.Add(
            (
                AttributeListFormatter.Instance,
                [SyntaxKind.AttributeList]
            )
        );

        registrations.Add(
            (
                AttributeFormatter.Instance,
                [SyntaxKind.Attribute]
            )
        );

        registrations.Add(
            (
                AttributeArgumentListFormatter.Instance,
                [SyntaxKind.AttributeArgumentList]
            )
        );

        registrations.Add(
            (
                AttributeArgumentFormatter.Instance,
                [SyntaxKind.AttributeArgument]
            )
        );

        registrations.Add(
            (
                AttributeTargetSpecifierFormatter.Instance,
                [SyntaxKind.AttributeTargetSpecifier]
            )
        );
    }
}
