using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class TypeDeclarationWidthExtensions
{
    /// <summary>
    /// Line code width, excluding indentation, above which declarations apply attribute and constraint-section
    /// placement, and class, struct, record, union and interface declarations also body and base-list placement,
    /// independently of maximum line width.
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

    /// <summary>
    /// Tests declaration width for base-list placement. A list that spans lines only through breaks its owners will
    /// join (<paramref name="baseListStaysMultiline"/> is false) is measured on its joined line.
    /// </summary>
    /// <example><code><![CDATA[
    /// class D : Base
    ///     <int>, System.IDisposable
    /// ]]></code>
    /// At max_line_length = 36 and declaration level 1, the joined line <c>"    class D : Base&lt;int&gt;, System.IDisposable"</c>
    /// is 43 columns: true, although the colon line alone fits.
    /// </example>
    internal static bool IsBasePlacementWidthExceeded(
        this SyntaxNode node,
        BaseListSyntax baseList,
        bool? baseListStaysMultiline,
        FormattingOptions options,
        CancellationToken cancellationToken
    ) =>
        node.IsTypeDeclarationPlacementWidthExceeded(baseList.ColonToken, options, cancellationToken)
        || (
            baseListStaysMultiline == false
            && baseList.HasMultilineSpan(cancellationToken)
            && (
                node.IsJoinedMaxLineLengthExceeded(options, baseList.ColonToken, baseList.GetLastToken(), cancellationToken)
                || node.IsJoinedSyntaxLineWidthExceeded(
                    baseList.ColonToken,
                    baseList.GetLastToken(),
                    PlacementSyntaxWidthLimit,
                    options.IndentSize,
                    cancellationToken
                )
            )
        );
}
