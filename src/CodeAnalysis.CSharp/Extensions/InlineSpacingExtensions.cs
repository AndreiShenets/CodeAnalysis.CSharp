using System;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

/// <summary>The separator an owner requires at an inline gap.</summary>
internal enum InlineSeparator
{
    None,
    Space
}

internal static class InlineSpacingExtensions
{
    /// <summary>
    /// Sets the gap between two adjacent tokens to the required separator when both share a line and the gap holds
    /// only whitespace. Otherwise returns both tokens unchanged.
    /// </summary>
    internal static (SyntaxToken Left, SyntaxToken Right) WithInlineSpacing(
        this SyntaxToken left,
        SyntaxToken right,
        InlineSeparator separator
    ) =>
        throw new NotImplementedException();
}
