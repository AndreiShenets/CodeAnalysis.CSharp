using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>
/// The child-baseline rules formatters share: the attached arms every owner applies first, and the default relation
/// for children no owner arm covers.
/// </summary>
internal static class ChildBaselines
{
    /// <summary>
    /// The early generic child arms every owner applies before its own late arms: attached parameter, type-parameter
    /// and argument lists continue their preceding component; bodies, accessor and attribute lists and global
    /// statements share their parent's level; constraint clauses continue the declaration name. Null otherwise.
    /// </summary>
    /// <remarks>
    /// An owner's <see cref="ISyntaxFormatter.GetChildBaseline"/> returns its own arms that must win over these
    /// first, then this result when present, then its remaining arms, then <see cref="GetDefaultChildBaseline"/>.
    /// </remarks>
    internal static (SyntaxNodeOrToken Source, uint Offset)? GetAttachedChildBaseline(
        this FormatContext context,
        SyntaxNode parent,
        SyntaxNodeOrToken child
    )
    {
        switch (child.Kind())
        {
            case
                SyntaxKind.ParameterList
                or SyntaxKind.TypeParameterList
                or SyntaxKind.ArgumentList
            when !context.IsLineLeading(child):
                return (GetPrecedingDirectComponent(parent, child), 0u);

            case
                SyntaxKind.Block
                or SyntaxKind.AccessorList
                or SyntaxKind.AttributeList
                or SyntaxKind.GlobalStatement
                or SyntaxKind.VariableDeclaration
                or SyntaxKind.ScopedType
                or SyntaxKind.RefType
            :
                return (parent, 0u);

            case SyntaxKind.TypeParameterConstraintClause:
                return context.IsLineLeading(child)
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
    internal static (SyntaxNodeOrToken Source, uint Offset) GetDefaultChildBaseline(
        this FormatContext context,
        SyntaxNode parent,
        SyntaxNodeOrToken child
    )
    {
        if (context.GetAttachedChildBaseline(parent, child) is { } attached)
        {
            return attached;
        }

        bool lineLeading = context.IsLineLeading(child);

        // An inline access chain with hops takes the level of the line it starts on, so its hops lead their lines
        // one level beyond that line, such as after a foreach header's in.
        if (!lineLeading
            && child.AsNode() is ExpressionSyntax expression
            && expression.IsHopChainRoot()
        )
        {
            return (
                context.GetLineLeadingToken(context.FirstToken(child)),
                0u
            );
        }

        return !lineLeading || parent is GlobalStatementSyntax
            ? (parent, 0u)
            : (parent, 1u);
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
    internal static (SyntaxNodeOrToken Source, uint Offset) ApplyGuardedParentheses(
        this FormatContext context,
        SyntaxNode parent,
        SyntaxNodeOrToken part,
        SyntaxToken keyword,
        SyntaxToken openParen,
        SyntaxToken closeParen,
        (SyntaxNodeOrToken Source, uint Offset) relation,
        SyntaxToken awaitKeyword = default
    )
    {
        if (openParen.RawKind == 0)
        {
            return relation;
        }

        bool parenGuarded = !context.OnSameLine(keyword, openParen);

        bool keywordGuarded =
            awaitKeyword.RawKind != 0
            && !context.OnSameLine(awaitKeyword, keyword);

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

        int start = context.FirstToken(part).SpanStart;

        bool inside =
            start > openParen.SpanStart
            && start <= closeParen.SpanStart;

        return inside && relation.Source == parent
            ? (openParen, relation.Offset)
            : relation;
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
    private static SyntaxNodeOrToken GetDeclarationNameComponent(SyntaxNode declaration) =>
        declaration switch
        {
            MethodDeclarationSyntax method => method.Identifier,
            LocalFunctionStatementSyntax function => function.Identifier,

            TypeDeclarationSyntax type
                when type.Identifier.RawKind != 0
                => type.Identifier,

            DelegateDeclarationSyntax @delegate => @delegate.Identifier,
            _ => declaration
        };
}
