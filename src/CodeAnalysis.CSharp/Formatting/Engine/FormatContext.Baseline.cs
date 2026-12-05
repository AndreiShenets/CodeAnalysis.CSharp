using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Structural baselines: indentation levels resolved from syntax relationships and line-leading placement in the
/// current layout, by walking <c>(Source, Offset)</c> relations up the connected tree. Nothing is cached.
/// </summary>
internal sealed partial class FormatContext
{
    /// <summary>
    /// Returns a part's structural indentation level in the current layout: the sum of offsets along its chain of
    /// baseline sources up to the root.
    /// </summary>
    /// <example>In this level-1 member, <c>T</c>, <c>U</c> and the comma resolve to level 3 and the angle brackets
    /// to level 2, whatever their authored whitespace:
    /// <code>
    /// void
    ///     M&lt;T,
    ///         U
    ///     &gt;() { }
    /// </code></example>
    internal uint GetBaseline(SyntaxNodeOrToken part)
    {
        uint total = 0;
        SyntaxNodeOrToken current = part;
        int steps = 0;

        while (current.RawKind != 0)
        {
            if ((++steps & 0xFF) == 0)
            {
                CancellationToken.ThrowIfCancellationRequested();
            }

            (SyntaxNodeOrToken source, uint offset) = GetRelation(current);

            total += offset;
            current = source;
        }

        return total;
    }

    /// <summary>
    /// The baseline of standalone comments before a part: closing braces and parentheses keep their comments one
    /// level inside.
    /// </summary>
    internal uint GetLeadingTriviaBaseline(SyntaxNodeOrToken part)
    {
        uint baseline = GetBaseline(part);

        return part.Kind() is SyntaxKind.CloseBraceToken or SyntaxKind.CloseParenToken
            ? baseline + 1
            : baseline;
    }

    /// <summary>
    /// The default child baseline: shared beginnings and attached list parts inherit, line-leading code adds one
    /// level, inline code continues its parent's level.
    /// </summary>
    internal (SyntaxNodeOrToken Source, uint Offset) GetDefaultChildBaseline(SyntaxNode parent, SyntaxNodeOrToken child)
    {
        bool lineLeading = IsLineLeading(child);

        return (child.Kind(), parent) switch
        {
            (SyntaxKind.ParameterList or SyntaxKind.TypeParameterList or SyntaxKind.ArgumentList, _)
                when !lineLeading
                => (GetPrecedingDirectComponent(parent, child), 0u),

            (SyntaxKind.Block or SyntaxKind.AccessorList or SyntaxKind.AttributeList or SyntaxKind.GlobalStatement, _)
                => (parent, 0u),

            (SyntaxKind.TypeParameterConstraintClause, _)
                => lineLeading
                    ? (GetDeclarationNameComponent(parent), 1u)
                    : (GetPrecedingDirectComponent(parent, child), 0u),

            // An inline access chain with hops takes the level of the line it starts on, so its hops lead their
            // lines one level beyond that line, such as after a foreach header's in.
            _ when !lineLeading
                && child.AsNode() is ExpressionSyntax expression
                && expression.IsHopChainRoot()
                => (GetLineLeadingToken(FirstToken(child)), 0u),

            _ when !lineLeading => (parent, 0u),

            (_, GlobalStatementSyntax) => (parent, 0u),

            _ => (parent, 1u)
        };
    }

    /// <summary>Returns the direct component of <paramref name="parent"/> just before <paramref name="part"/>.</summary>
    internal static SyntaxNodeOrToken GetPrecedingDirectComponent(SyntaxNode parent, SyntaxNodeOrToken part)
    {
        SyntaxNodeOrToken preceding = parent;

        // Attachment inherits a sibling's resolved start, never a closing line inside its interior.
        foreach (SyntaxNodeOrToken component in parent.ChildNodesAndTokens())
        {
            if (component == part)
            {
                break;
            }

            preceding = component;
        }

        return preceding;
    }

    /// <summary>Returns the name component that a declaration's constraint clauses continue from.</summary>
    internal static SyntaxNodeOrToken GetDeclarationNameComponent(SyntaxNode declaration) =>
        declaration switch
        {
            MethodDeclarationSyntax method => method.Identifier,
            LocalFunctionStatementSyntax function => function.Identifier,
            TypeDeclarationSyntax type when type.Identifier.RawKind != 0 => type.Identifier,
            DelegateDeclarationSyntax @delegate => @delegate.Identifier,
            _ => declaration
        };

    /// <summary>
    /// Returns the first non-attribute token of an attributed host, so its header shares the host's structural
    /// start independently of breaks inside preceding attribute lists.
    /// </summary>
    /// <example>For <c>[In]</c> / <c>ref int value</c>, returns <c>ref</c>.</example>
    internal static SyntaxToken GetFirstHeaderToken(SyntaxNode node)
    {
        SyntaxList<AttributeListSyntax> attributes = node.GetAttributeLists();

        return attributes.Count == 0
            ? node.GetFirstToken()
            : attributes[attributes.Count - 1].GetLastToken().GetNextToken();
    }

    /// <summary>
    /// Tests whether two header tokens will share a line once the header's parts join their own breaks: every break
    /// between them sits inside a part whose owner will join it. Predicts without width.
    /// </summary>
    /// <example><c>int</c> / <c>[] M()</c>: true for <c>int</c> and <c>M</c>, since the array type joins.
    /// <c>int</c> / <c>M()</c>: false, since the method keeps its own break.</example>
    internal bool ConnectsAfterPartJoins(SyntaxNode declaration, SyntaxToken first, SyntaxToken last)
    {
        SyntaxToken token = first;

        while (token.SpanStart < last.SpanStart)
        {
            CancellationToken.ThrowIfCancellationRequested();

            SyntaxToken next = NextToken(token);

            if (next.RawKind == 0)
            {
                break;
            }

            if (!OnSameLine(token, next))
            {
                SyntaxNode owner = token.Parent!;

                while (!owner.Span.Contains(next.Span))
                {
                    owner = owner.Parent!;
                }

                if (owner == declaration || WillBeMultiline(owner, includeWidth: false))
                {
                    return false;
                }
            }

            token = next;
        }

        return true;
    }

    private (SyntaxNodeOrToken Source, uint Offset) GetRelation(SyntaxNodeOrToken part)
    {
        SyntaxNode? parent = part.Parent;

        if (parent is null)
        {
            return (default, 0);
        }

        // Resolve a shared beginning through the parent, never back through its own first token.
        if (FirstToken(part) == GetFirstHeaderToken(parent))
        {
            return (parent, 0);
        }

        // A declaration or ref/scoped type sits on its host's line; an expanded header section of a for, using,
        // fixed or foreach statement sits one level beyond the statement.
        if (part.Kind() is SyntaxKind.VariableDeclaration or SyntaxKind.ScopedType or SyntaxKind.RefType)
        {
            bool headerSection =
                IsLineLeading(part)
                && (
                    (
                        part.IsKind(SyntaxKind.VariableDeclaration)
                        && parent is ForStatementSyntax or UsingStatementSyntax or FixedStatementSyntax
                    )
                    || (
                        part.Kind() is SyntaxKind.RefType or SyntaxKind.ScopedType
                        && parent is CommonForEachStatementSyntax
                    )
                );

            return (parent, headerSection ? 1u : 0u);
        }

        return FormatterRegistry.Get(parent) is { } formatter
            ? formatter.GetChildBaseline(parent, part, this)
            : GetDefaultChildBaseline(parent, part);
    }
}
