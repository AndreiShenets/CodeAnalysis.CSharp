using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

internal static class AttributeHostSyntaxExtensions
{
    /// <summary>
    /// Gets the direct attribute sequence of valid attributed host families, without inspecting descendants.
    /// Parser-only attribute properties on other syntax do not grant host formatting ownership.
    /// </summary>
    /// <example><c>[A] class C { }</c> returns the class's one list; its method's lists are not included.</example>
    internal static SyntaxList<AttributeListSyntax> GetAttributeLists(this SyntaxNode node) =>
        node switch
        {
            BaseTypeDeclarationSyntax declaration => declaration.AttributeLists,
            BaseMethodDeclarationSyntax declaration => declaration.AttributeLists,
            BasePropertyDeclarationSyntax declaration => declaration.AttributeLists,
            BaseFieldDeclarationSyntax declaration => declaration.AttributeLists,
            DelegateDeclarationSyntax declaration => declaration.AttributeLists,
            EnumMemberDeclarationSyntax member => member.AttributeLists,
            AccessorDeclarationSyntax accessor => accessor.AttributeLists,
            LocalFunctionStatementSyntax function => function.AttributeLists,
            ParameterSyntax parameter => parameter.AttributeLists,
            TypeParameterSyntax parameter => parameter.AttributeLists,
            ParenthesizedLambdaExpressionSyntax lambda => lambda.AttributeLists,
            CompilationUnitSyntax compilation => compilation.AttributeLists,
            _ => default
        };

    /// <summary>
    /// Normalizes only inter-list and final-list/following-code boundaries at the host's structural baseline,
    /// removing blank lines between a declaration's lists and before the declaration; comments stay.
    /// Physical multiline sequences, multiline host content, and applicable width pressure split the whole sequence,
    /// retaining exterior grouping. Host observation excludes attributes and terminating-token exterior trivia;
    /// compilation-unit attributes do not treat unrelated file contents as their host. A supplied host parameter list
    /// is classified as it will be after its own empty-interior join. The sequence also splits when the first list's
    /// line code, excluding indentation, exceeds the 50-character declaration placement syntax width.
    /// The first opener, list interiors, other host boundaries, and compilation-unit EOF trivia stay with their owners.
    /// </summary>
    /// <example>At level 1 with default options:
    /// <code>
    /// // Before:
    ///     [System.Obsolete]
    ///     [System.CLSCompliant(false)] void M() { }
    /// // After:
    ///     [System.Obsolete]
    ///     [System.CLSCompliant(false)]
    ///     void M() { }
    /// // Before (multiline host content):
    ///     [System.Obsolete] struct S
    ///     { }
    /// // After:
    ///     [System.Obsolete]
    ///     struct S
    ///     { }
    /// // Before and After (short inline sequence, Changed = false):
    ///     [System.Obsolete] void M() { }
    /// // Before and After (the supplied empty list joins on its own, Changed = false):
    ///     [System.Obsolete] void M(
    ///     ) { }
    /// </code></example>
    internal static (TNode Node, bool Changed) ReformatAttributeSequence<TNode>(
        this TNode node,
        FormattingOptions options,
        uint indentCount,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken,
        ParameterListSyntax? emptyJoinList = null,
        BaseListSyntax? singleLineBaseList = null
    ) where TNode : SyntaxNode
    {
        SyntaxList<AttributeListSyntax> lists = node.GetAttributeLists();

        bool splitForWidth =
            lists.Count > 0
            && (
                node.IsAttributeLineLengthExceeded(lists[0], options, cancellationToken)
                || node.IsSyntaxLineWidthExceeded(
                    lists[0].OpenBracketToken,
                    TypeDeclarationWidthExtensions.PlacementSyntaxWidthLimit,
                    options.IndentSize,
                    cancellationToken
                )
            );

        SyntaxList<TypeParameterConstraintClauseSyntax> clauses =
            node switch
            {
                TypeDeclarationSyntax type => type.ConstraintClauses,
                DelegateDeclarationSyntax @delegate => @delegate.ConstraintClauses,
                MethodDeclarationSyntax method => method.ConstraintClauses,
                LocalFunctionStatementSyntax function => function.ConstraintClauses,
                _ => default
            };

        bool hostMultiline =
            lists.Count > 0
            && node is not CompilationUnitSyntax
            && TextSpan.FromBounds(lists.Last().CloseBracketToken.GetNextToken().SpanStart, node.Span.End)
                .IsMultilineAfterJoins(emptyJoinList, clauses, node.SyntaxTree, cancellationToken, singleLineBaseList);

        return node.NormalizeAttributeSequence(options, indentCount, newLine, cancellationToken, hostMultiline || splitForWidth);
    }

    /// <summary>
    /// Applies required exterior sequence placement without a width decision. The shared sequence width operation
    /// calls the same boundary transformation after deciding expansion; list interiors remain child-owned.
    /// </summary>
    /// <example>At level 1, a physical break separates the complete sequence:
    /// <code>
    /// // Before:
    ///     [A]
    ///     [B] void M() { }
    /// // After:
    ///     [A]
    ///     [B]
    ///     void M() { }
    /// </code>
    /// A single-line sequence stays inline here even when overlong; its scheduled width operation decides expansion.</example>
    internal static (TNode Node, bool Changed) NormalizeAttributeSequence<TNode>(
        this TNode node,
        FormattingOptions options,
        uint indentCount,
        SyntaxTrivia newLine,
        CancellationToken cancellationToken,
        bool breakRequired = false
    ) where TNode : SyntaxNode
    {
        SyntaxList<AttributeListSyntax> lists = node.GetAttributeLists();
        if (lists.Count == 0)
        {
            return (node, false);
        }

        SyntaxToken last = lists.Last().CloseBracketToken;
        SyntaxToken following = last.GetNextToken();
        bool hasFollowing = following.RawKind != 0 && !following.IsKind(SyntaxKind.EndOfFileToken);
        SyntaxToken end = hasFollowing ? following : last;
        bool split =
            breakRequired
            || !lists[0].OpenBracketToken.Span.ConnectsOnTheSameLineWith(end.Span, node.SyntaxTree, cancellationToken);

        List<SyntaxNodeOrToken> parts = [];
        foreach (AttributeListSyntax list in lists)
        {
            parts.Add(list);
        }

        if (hasFollowing)
        {
            parts.Add(following);
        }

        // A declaration's attribute lists and the declaration keep no blank lines between them; comments stay.
        // File-level attributes keep their authored grouping with the code after them.
        return node.ReformatBoundaries(
            parts,
            node is CompilationUnitSyntax
                ? BoundaryLayout.Grouped(indentCount, split)
                : BoundaryLayout.Structural(indentCount, split),
            options,
            newLine,
            cancellationToken
        );
    }

    /// <summary>
    /// Measures a compact attribute list's current line in its host's authorized width context.
    /// Declaration hosts exclude enclosing and neighboring declarations; entries retain their full containing line.
    /// </summary>
    /// <example><code>
    /// [A] void M() { } int veryLongNeighbor;
    /// </code>
    /// For M's attribute step the measured declaration is <c>"[A] void M() { } "</c>, 17 units including trailing space.
    /// Limit 16 returns true; limit 17 returns false. The neighboring field does not contribute.</example>
    internal static bool IsAttributeLineLengthExceeded(
        this SyntaxNode host,
        AttributeListSyntax list,
        FormattingOptions options,
        CancellationToken cancellationToken
    ) =>
        host is MemberDeclarationSyntax or LocalFunctionStatementSyntax or AccessorDeclarationSyntax
            ? host.IsMaxLineLengthExceeded(options, list.OpenBracketToken, cancellationToken)
            : list.OpenBracketToken.IsMaxLineLengthExceeded(options, cancellationToken);
}
