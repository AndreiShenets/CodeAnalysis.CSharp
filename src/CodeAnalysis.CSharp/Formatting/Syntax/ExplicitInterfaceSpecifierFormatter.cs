using System;
using System.Collections.Generic;
using System.Linq;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>
/// Normalizes only the name/terminal-dot boundary at one level beyond the specifier's supplied
/// starting-line baseline. Preserves inline spacing and authored separation; comments may require
/// a break. Neither width nor multiline name content introduces a dot break. The name's interior,
/// the specifier's exterior start and its following host token remain unchanged.
/// </summary>
/// <example>At specifier baseline 2 with default options:
/// <code><![CDATA[
/// // Before:
/// class C : System.IDisposable
/// {
///     void
///         System.IDisposable
///
/// .Dispose()
///     { }
/// }
/// // After:
/// class C : System.IDisposable
/// {
///     void
///         System.IDisposable
///             .Dispose()
///     { }
/// }
/// // Inline System.IDisposable.Dispose() is unchanged, even when overlong.
/// ]]></code></example>
internal sealed class ExplicitInterfaceSpecifierFormatter : SyntaxFormatter<ExplicitInterfaceSpecifierSyntax>
{
    internal static ExplicitInterfaceSpecifierFormatter Instance { get; } = new();

    protected override void ReformatLayout(ExplicitInterfaceSpecifierSyntax node, FormatContext context) =>
        _ = context.ReformatBoundaries([node.Name, node.DotToken], BoundaryLayout.Structural(context.GetBaseline(node) + 1, breakRequired: false));

    protected override void NormalizeInlineSpacing(ExplicitInterfaceSpecifierSyntax node, FormatContext context) =>
        context.SetOwnedInlineSpacing(node, (left, right) => InlineSeparatorFor(node, left, right));

    private static InlineSeparator? InlineSeparatorFor(ExplicitInterfaceSpecifierSyntax node, SyntaxNodeOrToken left, SyntaxNodeOrToken right) =>
        (left, right) switch
        {
            _ when left.Is(node.Name) => InlineSeparator.None,
            _ => null
        };
}
