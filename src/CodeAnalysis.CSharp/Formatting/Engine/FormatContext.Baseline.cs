using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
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

        while (current.RawKind != 0)
        {
            CancellationToken.ThrowIfCancellationRequested();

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

        return FormatterRegistry.Get(parent.Kind()) is { } formatter
            ? formatter.GetChildBaseline(parent, part, this)
            : this.GetDefaultChildBaseline(parent, part);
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
