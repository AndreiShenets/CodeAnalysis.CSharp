using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AttributeHostSyntaxExtensions
{
    /// <summary>
    /// Gets the direct attribute sequence of valid attributed host families, without inspecting descendants.
    /// Parser-only attribute properties on other syntax do not grant host formatting ownership.
    /// </summary>
    /// <example><c>[A] class C { }</c> returns the class's one list; its method's lists are not included.</example>
    internal static SyntaxList<AttributeListSyntax> GetAttributeLists(this SyntaxNode node) =>
        node switch
        {
            BaseTypeDeclarationSyntax declaration => declaration.AttributeLists,
            BaseMethodDeclarationSyntax declaration => declaration.AttributeLists,
            BasePropertyDeclarationSyntax declaration => declaration.AttributeLists,
            BaseFieldDeclarationSyntax declaration => declaration.AttributeLists,
            DelegateDeclarationSyntax declaration => declaration.AttributeLists,
            EnumMemberDeclarationSyntax member => member.AttributeLists,
            AccessorDeclarationSyntax accessor => accessor.AttributeLists,
            LocalFunctionStatementSyntax function => function.AttributeLists,
            ParameterSyntax parameter => parameter.AttributeLists,
            TypeParameterSyntax parameter => parameter.AttributeLists,
            ParenthesizedLambdaExpressionSyntax lambda => lambda.AttributeLists,
            CompilationUnitSyntax compilation => compilation.AttributeLists,
            _ => default
        };
}
