using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// Structural baselines: indentation levels resolved from syntax relationships and line-leading placement in the
/// current layout, by walking <c>(Source, Offset)</c> relations up the connected tree. Only the layout-independent
/// shared-beginning hops are cached, so a long left-nested chain resolves in one step.
/// </summary>
internal sealed partial class FormatContext
{
    private readonly Dictionary<SyntaxNode, SyntaxNode> _sharedBeginningRoots = [];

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

            if (current.AsNode() is { } node)
            {
                current = GetSharedBeginningRoot(node);
            }

            (SyntaxNodeOrToken source, uint offset) = GetRelation(current);

            total += offset;
            current = source;
        }

        return total;
    }

    /// <summary>
    /// Returns the outermost ancestor that <paramref name="node"/> reaches through shared-beginning relations: each
    /// starts with its parent's first header token, so it resolves from the parent at offset 0 in every layout.
    /// </summary>
    /// <example>In <c>a + b + c</c>, <c>a</c> and <c>a + b</c> return the whole expression.</example>
    private SyntaxNode GetSharedBeginningRoot(SyntaxNode node)
    {
        List<SyntaxNode>? path = null;
        SyntaxNode current = node;

        while (true)
        {
            if (_sharedBeginningRoots.TryGetValue(current, out SyntaxNode? cached))
            {
                current = cached;

                break;
            }

            if (current.Parent is not { } parent || FirstToken(current) != GetFirstHeaderToken(parent))
            {
                break;
            }

            (path ??= []).Add(current);
            current = parent;
        }

        if (path is not null)
        {
            foreach (SyntaxNode member in path)
            {
                _sharedBeginningRoots[member] = current;
            }
        }

        return current;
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
    /// The early generic child arms every owner applies before its own late arms: attached parameter, type-parameter
    /// and argument lists continue their preceding component; bodies, accessor and attribute lists and global
    /// statements share their parent's level; constraint clauses continue the declaration name. Null otherwise.
    /// </summary>
    /// <remarks>
    /// An owner's <see cref="ISyntaxFormatter.GetChildBaseline"/> returns its own arms that must win over these
    /// first, then this result when present, then its remaining arms, then <see cref="GetDefaultChildBaseline"/>.
    /// </remarks>
    internal (SyntaxNodeOrToken Source, uint Offset)? GetAttachedChildBaseline(SyntaxNode parent, SyntaxNodeOrToken child)
    {
        switch (child.Kind())
        {
            case SyntaxKind.ParameterList or SyntaxKind.TypeParameterList or SyntaxKind.ArgumentList
                when !IsLineLeading(child):
                return (GetPrecedingDirectComponent(parent, child), 0u);

            case SyntaxKind.Block or SyntaxKind.AccessorList or SyntaxKind.AttributeList or SyntaxKind.GlobalStatement:
                return (parent, 0u);

            case SyntaxKind.TypeParameterConstraintClause:
                return IsLineLeading(child)
                    ? (GetDeclarationNameComponent(parent), 1u)
                    : (GetPrecedingDirectComponent(parent, child), 0u);

            default:
                return null;
        }
    }

    /// <summary>
    /// The default child baseline: the attached arms, then an inline hop chain takes its line's level, inline code
    /// continues its parent's level, and line-leading code adds one level.
    /// </summary>
    internal (SyntaxNodeOrToken Source, uint Offset) GetDefaultChildBaseline(SyntaxNode parent, SyntaxNodeOrToken child)
    {
        if (GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        bool lineLeading = IsLineLeading(child);

        // An inline access chain with hops takes the level of the line it starts on, so its hops lead their lines
        // one level beyond that line, such as after a foreach header's in.
        if (!lineLeading && child.AsNode() is ExpressionSyntax expression && expression.IsHopChainRoot())
        {
            return (GetLineLeadingToken(FirstToken(child)), 0u);
        }

        return !lineLeading || parent is GlobalStatementSyntax
            ? (parent, 0u)
            : (parent, 1u);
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
    internal SyntaxToken GetFirstHeaderToken(SyntaxNode node)
    {
        SyntaxList<AttributeListSyntax> attributes = node.GetAttributeLists();

        return attributes.Count == 0
            ? FirstToken(node)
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

        return ApplyGuardedParentheses(parent, part, GetStructuralRelation(parent, part));
    }

    private (SyntaxNodeOrToken Source, uint Offset) GetStructuralRelation(SyntaxNode parent, SyntaxNodeOrToken part)
    {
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

    /// <summary>
    /// Moves guarded control-flow, catch-filter and keyword-operand parentheses one level in. When protective trivia
    /// keeps <c>(</c> below its keyword, <c>(</c> uses the owner baseline + 1 and parts through <c>)</c> that resolve
    /// from the owner resolve from <c>(</c> instead; when protective trivia keeps <c>foreach</c> or <c>using</c>
    /// below <c>await</c>, <c>(</c> follows that keyword's line.
    /// </summary>
    /// <example>At statement level 2, <c>(</c> and <c>)</c> use level 3 and the condition level 4:
    /// <code>
    /// while // keep
    ///     (
    ///         a
    ///     )
    ///     M();
    /// </code></example>
    private (SyntaxNodeOrToken Source, uint Offset) ApplyGuardedParentheses(
        SyntaxNode parent,
        SyntaxNodeOrToken part,
        (SyntaxNodeOrToken Source, uint Offset) relation
    )
    {
        (SyntaxToken keyword, SyntaxToken openParen, SyntaxToken closeParen) = GetGuardedParentheses(parent);

        if (openParen.RawKind == 0)
        {
            return relation;
        }

        bool parenGuarded = !OnSameLine(keyword, openParen);

        SyntaxToken awaitKeyword =
            parent switch
            {
                CommonForEachStatementSyntax statement => statement.AwaitKeyword,
                UsingStatementSyntax statement => statement.AwaitKeyword,
                _ => default
            };

        bool keywordGuarded = awaitKeyword.RawKind != 0 && !OnSameLine(awaitKeyword, keyword);

        if (!parenGuarded && !keywordGuarded)
        {
            return relation;
        }

        if (part == openParen)
        {
            return keywordGuarded
                ? (keyword, parenGuarded ? 1u : 0u)
                : (parent, 1u);
        }

        int start = FirstToken(part).SpanStart;
        bool inside = start > openParen.SpanStart && start <= closeParen.SpanStart;

        return inside && relation.Source == parent
            ? (openParen, relation.Offset)
            : relation;
    }

    private static (SyntaxToken Keyword, SyntaxToken OpenParen, SyntaxToken CloseParen) GetGuardedParentheses(
        SyntaxNode parent
    ) =>
        parent switch
        {
            IfStatementSyntax statement => (statement.IfKeyword, statement.OpenParenToken, statement.CloseParenToken),
            WhileStatementSyntax statement
                => (statement.WhileKeyword, statement.OpenParenToken, statement.CloseParenToken),
            DoStatementSyntax statement => (statement.WhileKeyword, statement.OpenParenToken, statement.CloseParenToken),
            ForStatementSyntax statement => (statement.ForKeyword, statement.OpenParenToken, statement.CloseParenToken),
            SwitchStatementSyntax statement
                => (statement.SwitchKeyword, statement.OpenParenToken, statement.CloseParenToken),
            CommonForEachStatementSyntax statement
                => (statement.ForEachKeyword, statement.OpenParenToken, statement.CloseParenToken),
            UsingStatementSyntax statement
                => (statement.UsingKeyword, statement.OpenParenToken, statement.CloseParenToken),
            LockStatementSyntax statement => (statement.LockKeyword, statement.OpenParenToken, statement.CloseParenToken),
            FixedStatementSyntax statement
                => (statement.FixedKeyword, statement.OpenParenToken, statement.CloseParenToken),
            CatchFilterClauseSyntax filter => (filter.WhenKeyword, filter.OpenParenToken, filter.CloseParenToken),
#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.
            UnsafeExpressionSyntax expression => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
#pragma warning restore RSEXPERIMENTAL006
            CheckedExpressionSyntax expression => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
            SizeOfExpressionSyntax expression => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
            TypeOfExpressionSyntax expression => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
            DefaultExpressionSyntax expression => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
            MakeRefExpressionSyntax expression => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
            RefTypeExpressionSyntax expression => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
            RefValueExpressionSyntax expression => (expression.Keyword, expression.OpenParenToken, expression.CloseParenToken),
            _ => default
        };
}
