using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Places the catch declaration's type, name and <c>)</c> inside its parentheses.</summary>
/// <example>With clause level 2 and default options:
/// <code>
/// // Before (the name joins; the authored break before ')' keeps the parentheses separated):
///         catch (System.Exception
///             e
///         )
/// // After:
///         catch (
///             System.Exception e
///         )
/// // Before:
///         catch (System.Exception // keep
///             e)
/// // After:
///         catch (
///             System.Exception // keep
///                 e
///         )
/// </code>
/// </example>
internal sealed class CatchDeclarationFormatter : SyntaxFormatter<CatchDeclarationSyntax>
{
    internal static CatchDeclarationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(CatchDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.OpenParenToken) => InlineSeparator.None,
                    _ when left.Is(node.Identifier) => InlineSeparator.None,
                    _ when right.Is(node.Identifier) => InlineSeparator.Space,
                    _ when right.Is(node.CloseParenToken) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(CatchDeclarationSyntax node, FormatContext context)
    {
        if (node.Identifier.RawKind != 0)
        {
            _ = context.JoinWhitespaceOnly(node.Type, node.Identifier, InlineSeparator.Space);
        }
    }

    protected override void ReformatLayout(CatchDeclarationSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);
        bool leading = context.IsLeading(node);
        bool multilineType = context.WillBeMultiline(node.Type);
        bool hasName = node.Identifier.RawKind != 0;
        SyntaxToken typeStart = node.Type.GetFirstToken();

        SyntaxToken last =
            hasName
                ? node.Identifier
                : node.Type.GetLastToken();

        bool multiline =
            multilineType
            || (
                hasName
                && !context.OnSameLine(node.Type, node.Identifier)
            );

        bool closerBreak = !context.OnSameLine(last, node.CloseParenToken);

        _ = context.ReformatBoundary(
            node.OpenParenToken,
            node.Type,
            BoundaryLayout.Structural(
                indent + 1,
                breakRequired: multiline || closerBreak
            )
        );

        if (hasName)
        {
            _ = context.ReformatBoundary(
                node.Type,
                node.Identifier,
                BoundaryLayout.Structural(indent + 2, breakRequired: false)
            );
        }

        bool headerInline = context.OnSameLine(node.OpenParenToken, typeStart);

        _ = context.ReformatBoundary(
            last,
            node.CloseParenToken,
            BoundaryLayout.Structural(
                indent,
                breakRequired: multiline || closerBreak || !headerInline
            )
        );

        if (!leading
            && headerInline
            && !context.FollowsNarrowLeftPart(typeStart)
            && context.IsMaxLineLengthExceeded(node.OpenParenToken)
        )
        {
            _ = context.ReformatBoundary(
                node.OpenParenToken,
                node.Type,
                BoundaryLayout.Structural(indent + 1, breakRequired: true)
            );

            _ = context.ReformatBoundary(
                last,
                node.CloseParenToken,
                BoundaryLayout.Structural(indent, breakRequired: true)
            );
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        CatchDeclarationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            SyntaxKind.CloseParenToken => (parent, 0u),

            SyntaxKind.IdentifierToken
                when context.IsLineLeading(child)
                => (parent.Type, 1u),

            _ => context.GetDefaultChildBaseline(parent, child)
        };
}
