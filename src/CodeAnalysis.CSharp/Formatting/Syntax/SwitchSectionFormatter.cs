using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Chops the section.</summary>
/// <example>With section level 3 and default options:
/// <code>
/// // Before:
///             case 1: case 2: {
///                     M();
///                 } break;
/// // After:
///             case 1:
///             case 2:
///                 {
///                     M();
///                 }
///
///                 break;
/// </code>
/// An already chopped <c>default:</c> followed by <c>return;</c> one level in is unchanged.
/// </example>
internal sealed class SwitchSectionFormatter : SyntaxFormatter<SwitchSectionSyntax>
{
    internal static SwitchSectionFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(SwitchSectionSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.IsIn(node.Labels) => InlineSeparator.Space,
                    _ when left.IsIn(node.Statements) => InlineSeparator.Space,
                    _ => null
                }
        );

    protected override void ReformatLayout(SwitchSectionSyntax node, FormatContext context)
    {
        uint indent = context.GetBaseline(node);

        _ = context.ReformatBoundaries(
            node.Labels,
            BoundaryLayout.Structural(indent, breakRequired: true)
        );

        if (node.Statements.Count == 0)
        {
            return;
        }

        StatementSyntax first = node.Statements[0];
        uint firstIndent = StatementLayout.GetStartIndent(first, indent + 1);

        _ = context.ReformatBoundary(
            node.Labels.Last(),
            first,
            BoundaryLayout.Structural(firstIndent, breakRequired: true)
        );

        for (int index = 1; index < node.Statements.Count; index++)
        {
            StatementSyntax previous = node.Statements[index - 1];
            StatementSyntax statement = node.Statements[index];
            uint statementIndent = StatementLayout.GetStartIndent(statement, indent + 1);

            _ = context.ReformatBoundary(
                previous,
                statement,
                BoundaryLayout.BetweenStatements(statementIndent)
            );

            if (StatementLayout.RequiresGap(context, previous, statement))
            {
                _ = context.EnsureBlankLines(previous, statement);
            }
        }
    }

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        SwitchSectionSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child.Kind() switch
        {
            SyntaxKind.Block => (parent, 1u),

            SyntaxKind.CaseSwitchLabel
            or SyntaxKind.CasePatternSwitchLabel
            or SyntaxKind.DefaultSwitchLabel
                => (parent, 0u),

            _ => context.GetDefaultChildBaseline(parent, child)
        };
}
