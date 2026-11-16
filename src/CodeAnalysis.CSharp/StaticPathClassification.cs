using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Classifies the leading names of member-access chains that bind to a namespace or a named type, the chain's
/// static path. This is the formatter's only semantic input: the analyzer and the code fix classify once,
/// before formatting, and extensions read the result through <see cref="IsStaticPath"/> without receiving the
/// semantic model. Unresolved names are not static.
/// </summary>
/// <example>
/// <code><![CDATA[
/// System.Linq.Enumerable.Range(0, 1)  // System, System.Linq and System.Linq.Enumerable are static
/// global::System.Console.WriteLine()  // global::System and global::System.Console are static
/// items.Settings.Display              // nothing is static: items is a variable
/// List<int>.Empty.Count               // List<int> is static
/// ]]></code></example>
internal static class StaticPathClassification
{
    private static readonly SyntaxAnnotation StaticPathAnnotation = new(nameof(StaticPathAnnotation));

    /// <summary>
    /// Returns the root with each member-access prefix that binds to a namespace or named type annotated, or the
    /// original root when there is none. Annotations keep the text and spans unchanged and survive rewrites.
    /// </summary>
    /// <example>For <c>System.Console.WriteLine(value)</c>, annotates <c>System</c> and <c>System.Console</c>;
    /// <c>System.Console.WriteLine</c> binds to a method and stays unannotated.</example>
    internal static SyntaxNode AnnotateStaticPaths(
        this SyntaxNode root,
        SemanticModel semanticModel,
        CancellationToken cancellationToken
    )
    {
        List<ExpressionSyntax> staticPrefixes = [];

        foreach (SyntaxNode node in root.DescendantNodes())
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (node is not MemberAccessExpressionSyntax access
                || !access.IsKind(SyntaxKind.SimpleMemberAccessExpression)
                || access.Expression is not (
                    SimpleNameSyntax
                    or AliasQualifiedNameSyntax
                    or PredefinedTypeSyntax
                    or MemberAccessExpressionSyntax
                )
            )
            {
                continue;
            }

            if (semanticModel.GetSymbolInfo(access.Expression, cancellationToken).Symbol
                is INamespaceSymbol or INamedTypeSymbol
            )
            {
                staticPrefixes.Add(access.Expression);
            }
        }

        return staticPrefixes.Count == 0
            ? root
            : root.ReplaceNodes(
                staticPrefixes,
                static (_, rewritten) => rewritten.WithAdditionalAnnotations(StaticPathAnnotation)
            );
    }

    /// <summary>Tests whether an expression was classified as a static-path prefix.</summary>
    /// <example>True for <c>System.Console</c> in <c>System.Console.WriteLine(value)</c>; false for
    /// <c>items</c> in <c>items.Count</c>.</example>
    internal static bool IsStaticPath(this ExpressionSyntax expression) =>
        expression.HasAnnotation(StaticPathAnnotation);
}
