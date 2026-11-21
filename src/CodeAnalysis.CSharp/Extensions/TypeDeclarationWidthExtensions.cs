using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TypeDeclarationWidthExtensions
{
    /// <summary>Selects the declaration kinds that use the independent placement limit.</summary>
    /// <example><c>class C { }</c> returns true; an extension block or a delegate returns false.</example>
    internal static bool UsesTypeDeclarationPlacementWidth(this SyntaxNode node) =>
        node.Kind() switch
        {
            SyntaxKind.ClassDeclaration
                or SyntaxKind.StructDeclaration
                or SyntaxKind.InterfaceDeclaration
                or SyntaxKind.RecordDeclaration
                or SyntaxKind.RecordStructDeclaration => true,
#if ROSLYN_5_12_OR_GREATER
            SyntaxKind.UnionDeclaration => true,
#endif
            _ => false
        };

    /// <summary>Tests declaration width for attribute, body, constraint-section and base-list placement.</summary>
    /// <example><code>
    /// class ExtremelyLongDescriptiveTypeNameHere : IMarker { }
    /// </code>
    /// The brace line exceeds 50 characters even at the default maximum line length. Moving the body is eligible;
    /// moving the identifier still requires exceeding the configured maximum line length.
    /// </example>
    internal static bool IsTypeDeclarationPlacementWidthExceeded(
        this SyntaxNode node,
        SyntaxToken target,
        FormattingOptions options,
        CancellationToken cancellationToken
    ) =>
        node.IsMaxLineLengthExceeded(options, target, cancellationToken)
        || node.IsSyntaxLineWidthExceeded(target, 50, options.IndentSize, cancellationToken);
}
