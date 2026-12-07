using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats the owned boundaries of class or struct constraint syntax.</summary>
/// <example>With default options:
/// <code><![CDATA[
/// // Before:
/// class C<T> where T : class
///
///     ? { }
/// // After:
/// class C<T> where T : class? { }
/// // Before:
/// class C<T>
///     where T
///         : class // keep
///
///     ?
/// { }
/// // After:
/// class C<T>
///     where T
///         : class // keep
///             ?
/// { }
/// // Before and after (unchanged):
/// class C<T> where T : class ? { }
/// ]]></code></example>
internal sealed class ClassOrStructConstraintFormatter
    : SyntaxFormatter<ClassOrStructConstraintSyntax>
{
    internal static ClassOrStructConstraintFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ClassOrStructConstraintSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(
            node,
            (left, right) =>
                (left, right) switch
                {
                    _ when left.Is(node.ClassOrStructKeyword) => InlineSeparator.None,
                    _ => null
                }
        );

    protected override void Join(ClassOrStructConstraintSyntax node, FormatContext context)
    {
        if (node.QuestionToken.RawKind != 0)
        {
            _ = context.JoinWhitespaceOnly(node.ClassOrStructKeyword, node.QuestionToken, InlineSeparator.None);
        }
    }

    protected override void ReformatLayout(ClassOrStructConstraintSyntax node, FormatContext context)
    {
        if (node.QuestionToken.RawKind == 0)
        {
            return;
        }

        _ = context.PlaceHeaderBoundary(
            node.ClassOrStructKeyword,
            node.QuestionToken,
            context.GetBaseline(node.QuestionToken)
        );
    }

    protected override bool WillBeMultiline(
        ClassOrStructConstraintSyntax node,
        FormatContext context,
        bool includeWidth
    ) =>
        node.QuestionToken.RawKind != 0
        && context.StaysSeparated(node.ClassOrStructKeyword, node.QuestionToken);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ClassOrStructConstraintSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        child == parent.QuestionToken
            ? (
                context.GetLineLeadingToken(parent.GetFirstToken()),
                1u
            )
            : context.GetDefaultChildBaseline(parent, child);
}
