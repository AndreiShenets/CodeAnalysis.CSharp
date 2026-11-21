using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TypeDeclarationWidthExtensions
{
    /// <summary>
    /// Line code width, excluding indentation, above which class, struct, record, union and interface declarations
    /// apply attribute, body, constraint-section and base-list placement independently of maximum line width.
    /// These declarations pass it to shared operations; other hosts do not.
    /// </summary>
    internal const uint PlacementSyntaxWidthLimit = 50;

    /// <summary>Tests declaration width for body and base-list placement.</summary>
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
        || node.IsSyntaxLineWidthExceeded(target, PlacementSyntaxWidthLimit, options.IndentSize, cancellationToken);
}
