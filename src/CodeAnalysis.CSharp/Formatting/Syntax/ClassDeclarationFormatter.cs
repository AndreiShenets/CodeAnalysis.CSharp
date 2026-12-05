using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Formats class-owned header, attribute, constraint, body and member boundaries at the supplied baseline.</summary>
/// <example>With baseline 0, max_line_length = 30 and default indentation:
/// <code><![CDATA[
/// // Before:
/// class C<T>(int value) : B(value), IMarker where T : class;
/// // After:
/// class C<T>(int value)
///     : B(value), IMarker
///     where T : class;
/// ]]></code></example>
internal sealed class ClassDeclarationFormatter : SyntaxFormatter<ClassDeclarationSyntax>
{
    internal static ClassDeclarationFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(ClassDeclarationSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(ClassDeclarationSyntax node, SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
        (left, right) switch
        {
            _ when left.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ when left.Is(node.Keyword) => InlineSeparator.Space,
            _ when left.Is(node.OpenBraceToken) => InlineSeparator.Space,
            _ when left.IsIn(node.Members) => InlineSeparator.Space,
            _ when left.Is(node.CloseBraceToken) => InlineSeparator.None,
            _ when right.Is(node.OpenBraceToken) => InlineSeparator.Space,
            _ when right.Is(node.TypeParameterList) => InlineSeparator.None,
            _ when right.IsIn(node.ConstraintClauses) => InlineSeparator.Space,
            _ when right.Is(node.BaseList) => InlineSeparator.Space,
            _ when right.Is(node.ParameterList) => InlineSeparator.None,
            _ when right.Is(node.SemicolonToken) => InlineSeparator.None,
            _ when right.IsIn(node.AttributeLists) => InlineSeparator.None,
            _ when right.Is(node.Keyword) => InlineSeparator.Space,
            _ when right.IsIn(node.Modifiers) => InlineSeparator.Space,
            _ => null
        };

    protected override void Join(ClassDeclarationSyntax node, FormatContext context) =>
        TypeDeclarationLayout.Join(node, context);

    protected override void ReformatLayout(ClassDeclarationSyntax node, FormatContext context) =>
        TypeDeclarationLayout.Reformat(node, context);

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        ClassDeclarationSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) =>
        TypeDeclarationLayout.GetChildBaseline(parent, child, context);
}
