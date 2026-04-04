using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp;

internal sealed class StructuralHonestyIndentationWalker
{
    private readonly Dictionary<SyntaxNode, int> _cachedIndentationCounts =
        new(ReferenceSyntaxNodeComparer.Instance);

    private SyntaxNode ActiveRootCore { get; set; }

    internal StructuralHonestyIndentationWalker(SyntaxNode root)
    {
        ActiveRootCore = GetSyntaxRoot(root, CancellationToken.None);
        _cachedIndentationCounts[ActiveRootCore] = 0;
    }

    internal SyntaxNode ActiveRoot => ActiveRootCore;

    internal int CachedNodeCount => _cachedIndentationCounts.Count;

    internal int GetIndentationCount(SyntaxNode node, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        SyntaxNode requestedRoot = GetSyntaxRoot(node, cancellationToken);
        if (!ReferenceEquals(requestedRoot, ActiveRootCore))
        {
            ResetRoot(requestedRoot);
        }

        if (_cachedIndentationCounts.TryGetValue(node, out int indentCount))
        {
            return indentCount;
        }

        Stack<SyntaxNode> unresolvedPath = new();
        SyntaxNode current = node;

        while (!_cachedIndentationCounts.TryGetValue(current, out indentCount))
        {
            unresolvedPath.Push(current);
            current = current.Parent ?? ActiveRootCore;
        }

        while (unresolvedPath.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();

            SyntaxNode child = unresolvedPath.Pop();
            SyntaxNode? parent = child.Parent;

            if (parent is not null)
            {
                indentCount += GetAdditionalIndent(parent, child, cancellationToken);
            }

            _cachedIndentationCounts[child] = indentCount;
        }

        return indentCount;
    }

    private void ResetRoot(SyntaxNode newRoot)
    {
        ActiveRootCore = newRoot;
        _cachedIndentationCounts.Clear();
        _cachedIndentationCounts[ActiveRootCore] = 0;
    }

    private static SyntaxNode GetSyntaxRoot(SyntaxNode node, CancellationToken cancellationToken)
    {
        if (node.SyntaxTree is SyntaxTree syntaxTree)
        {
            return syntaxTree.GetRoot(cancellationToken);
        }

        SyntaxNode current = node;
        while (current.Parent is not null)
        {
            current = current.Parent;
        }

        return current;
    }

    private static int GetAdditionalIndent(
        SyntaxNode parent,
        SyntaxNode child,
        CancellationToken cancellationToken
    )
    {
        return ClassifyTransition(parent, child) switch
        {
            StructuralHonestyIndentationTransition.MemberBody
            or StructuralHonestyIndentationTransition.StatementBody => 1,

            StructuralHonestyIndentationTransition.ValueAnchorHost =>
                StartsOnLaterLine(parent.GetFirstToken(), child.GetFirstToken(), cancellationToken) ? 1 : 0,

            StructuralHonestyIndentationTransition.ValueAnchorValue =>
                StartsOnLaterLine(
                    ((EqualsValueClauseSyntax)parent).EqualsToken,
                    child.GetFirstToken(),
                    cancellationToken
                )
                    ? 1
                    : 0,

            StructuralHonestyIndentationTransition.AnchoredExpression =>
                StartsOnLaterLine(GetAnchorToken(parent), child.GetFirstToken(), cancellationToken) ? 1 : 0,

            StructuralHonestyIndentationTransition.AttachedInvocationBlock =>
                StartsOnLaterLine(parent.GetFirstToken(), child.GetFirstToken(), cancellationToken) ? 1 : 0,

            StructuralHonestyIndentationTransition.BlockEntry =>
                StartsOnLaterLine(
                    parent.GetFirstToken(),
                    child.GetFirstToken(),
                    cancellationToken
                )
                    ? 1
                    : 0,

            _ => 0,
        };
    }

    private static StructuralHonestyIndentationTransition ClassifyTransition(
        SyntaxNode parent,
        SyntaxNode child
    )
    {
        if (IsExcludedTransition(parent, child))
        {
            return StructuralHonestyIndentationTransition.Excluded;
        }

        if (parent is AwaitExpressionSyntax)
        {
            return StructuralHonestyIndentationTransition.AttachedKeyword;
        }

        if (parent is BaseArgumentListSyntax && child is ArgumentSyntax)
        {
            return StructuralHonestyIndentationTransition.BlockEntry;
        }

        if (parent is ArgumentSyntax)
        {
            return StructuralHonestyIndentationTransition.ArgumentComponent;
        }

        if (parent is InvocationExpressionSyntax && child is BaseArgumentListSyntax)
        {
            return StructuralHonestyIndentationTransition.AttachedInvocationBlock;
        }

        if (parent is EqualsValueClauseSyntax equalsValueClause && ReferenceEquals(child, equalsValueClause.Value))
        {
            return StructuralHonestyIndentationTransition.ValueAnchorValue;
        }

        if (child is EqualsValueClauseSyntax)
        {
            return StructuralHonestyIndentationTransition.ValueAnchorHost;
        }

        if (IsAnchoredExpression(parent, child))
        {
            return StructuralHonestyIndentationTransition.AnchoredExpression;
        }

        if (parent is CompilationUnitSyntax && child is MemberDeclarationSyntax)
        {
            return StructuralHonestyIndentationTransition.TopLevelMember;
        }

        if (parent is CompilationUnitSyntax && child is GlobalStatementSyntax)
        {
            return StructuralHonestyIndentationTransition.GlobalStatement;
        }

        if (parent is FileScopedNamespaceDeclarationSyntax && child is MemberDeclarationSyntax)
        {
            return StructuralHonestyIndentationTransition.TopLevelMember;
        }

        if (parent is BaseNamespaceDeclarationSyntax && child is MemberDeclarationSyntax)
        {
            return StructuralHonestyIndentationTransition.MemberBody;
        }

        if (parent is BaseTypeDeclarationSyntax && child is MemberDeclarationSyntax)
        {
            return StructuralHonestyIndentationTransition.MemberBody;
        }

        if (parent is AccessorListSyntax && child is AccessorDeclarationSyntax)
        {
            return StructuralHonestyIndentationTransition.MemberBody;
        }

        if (parent is GlobalStatementSyntax && child is StatementSyntax)
        {
            return StructuralHonestyIndentationTransition.GlobalStatement;
        }

        if (parent is BlockSyntax && child is StatementSyntax)
        {
            return StructuralHonestyIndentationTransition.StatementBody;
        }

        if (parent is SwitchSectionSyntax && child is StatementSyntax)
        {
            return StructuralHonestyIndentationTransition.StatementBody;
        }

        return StructuralHonestyIndentationTransition.None;
    }

    private static bool IsExcludedTransition(SyntaxNode parent, SyntaxNode child)
        => (parent is EnumMemberDeclarationSyntax && child is EqualsValueClauseSyntax)
            || parent is EqualsValueClauseSyntax { Parent: EnumMemberDeclarationSyntax };

    private static bool IsAnchoredExpression(SyntaxNode parent, SyntaxNode child)
        => parent switch
        {
            ReturnStatementSyntax returnStatement => ReferenceEquals(returnStatement.Expression, child),
            ThrowStatementSyntax throwStatement => ReferenceEquals(throwStatement.Expression, child),
            YieldStatementSyntax yieldStatement => ReferenceEquals(yieldStatement.Expression, child),
            ExpressionStatementSyntax expressionStatement => ReferenceEquals(expressionStatement.Expression, child),
            ArrowExpressionClauseSyntax arrowExpressionClause => ReferenceEquals(
                arrowExpressionClause.Expression,
                child
            ),
            AssignmentExpressionSyntax assignmentExpression => ReferenceEquals(
                assignmentExpression.Right,
                child
            ),
            _ => false,
        };

    private static SyntaxToken GetAnchorToken(SyntaxNode node)
        => node switch
        {
            ReturnStatementSyntax returnStatement => returnStatement.ReturnKeyword,
            ThrowStatementSyntax throwStatement => throwStatement.ThrowKeyword,
            YieldStatementSyntax yieldStatement => yieldStatement.YieldKeyword,
            ExpressionStatementSyntax expressionStatement => expressionStatement.GetFirstToken(),
            ArrowExpressionClauseSyntax arrowExpressionClause => arrowExpressionClause.ArrowToken,
            AssignmentExpressionSyntax assignmentExpression => assignmentExpression.OperatorToken,
            _ => node.GetFirstToken(),
        };

    private static bool StartsOnLaterLine(
        SyntaxToken anchorToken,
        SyntaxToken targetToken,
        CancellationToken cancellationToken
    )
    {
        SyntaxTree? syntaxTree = targetToken.SyntaxTree ?? anchorToken.SyntaxTree;
        if (syntaxTree is null)
        {
            return false;
        }

        int anchorLine = syntaxTree.GetLineSpan(anchorToken.Span, cancellationToken).StartLinePosition.Line;
        int targetLine = syntaxTree.GetLineSpan(targetToken.Span, cancellationToken).StartLinePosition.Line;

        return targetLine > anchorLine;
    }

    private enum StructuralHonestyIndentationTransition
    {
        None,
        Excluded,
        TopLevelMember,
        MemberBody,
        StatementBody,
        GlobalStatement,
        ValueAnchorHost,
        ValueAnchorValue,
        AnchoredExpression,
        AttachedKeyword,
        AttachedInvocationBlock,
        BlockEntry,
        ArgumentComponent,
    }

    private sealed class ReferenceSyntaxNodeComparer : IEqualityComparer<SyntaxNode>
    {
        internal static ReferenceSyntaxNodeComparer Instance { get; } = new();

        private ReferenceSyntaxNodeComparer()
        {
        }

        public bool Equals(SyntaxNode x, SyntaxNode y) => ReferenceEquals(x, y);

        public int GetHashCode(SyntaxNode obj)
            => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
    }
}
