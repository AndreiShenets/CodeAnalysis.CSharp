using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp;

internal static class StructuralHonesty
{
    internal static ImmutableArray<SyntaxKind> SupportedKinds { get; } =
        [
            SyntaxKind.MethodDeclaration,
            SyntaxKind.ExplicitInterfaceSpecifier,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.DelegateDeclaration,
            SyntaxKind.ExtensionBlockDeclaration,
            SyntaxKind.ConstructorDeclaration,
            SyntaxKind.ClassDeclaration,
            SyntaxKind.BaseConstructorInitializer,
            SyntaxKind.ThisConstructorInitializer,
            SyntaxKind.ArgumentList,
            SyntaxKind.BaseList,
            SyntaxKind.PrimaryConstructorBaseType,
            SyntaxKind.LocalFunctionStatement,
            SyntaxKind.ParameterList,
            SyntaxKind.BracketedParameterList,
            SyntaxKind.TypeParameterList,
            SyntaxKind.GenericName,
            SyntaxKind.ArrayType,
            SyntaxKind.ArrayRankSpecifier,
            SyntaxKind.PointerType,
            SyntaxKind.NullableType,
            SyntaxKind.TupleType,
            SyntaxKind.TupleElement,
            SyntaxKind.FunctionPointerType,
            SyntaxKind.FunctionPointerCallingConvention,
            SyntaxKind.FunctionPointerUnmanagedCallingConventionList,
            SyntaxKind.FunctionPointerParameterList,
            SyntaxKind.FunctionPointerParameter,
            SyntaxKind.TypeArgumentList,
            SyntaxKind.TypeParameterConstraintClause,
            SyntaxKind.ClassConstraint,
            SyntaxKind.StructConstraint,
            SyntaxKind.ConstructorConstraint,
            SyntaxKind.AllowsConstraintClause,
            SyntaxKind.RefStructConstraint,
            SyntaxKind.RecordStructDeclaration,
            SyntaxKind.Block,
            SyntaxKind.RefType,
            SyntaxKind.ScopedType,
            SyntaxKind.AttributeList,
            SyntaxKind.CompilationUnit,
            SyntaxKind.NamespaceDeclaration,
            SyntaxKind.FileScopedNamespaceDeclaration,
            SyntaxKind.UsingDirective,
            SyntaxKind.ExternAliasDirective,
            SyntaxKind.EnumDeclaration,
            SyntaxKind.EnumMemberDeclaration,
            SyntaxKind.PropertyDeclaration,
            SyntaxKind.AccessorList,
            SyntaxKind.IndexerDeclaration,
            SyntaxKind.EventDeclaration,
            SyntaxKind.EventFieldDeclaration,
            SyntaxKind.FieldDeclaration,
            SyntaxKind.DestructorDeclaration,
            SyntaxKind.OperatorDeclaration,
            SyntaxKind.ConversionOperatorDeclaration,
            SyntaxKind.GetAccessorDeclaration,
            SyntaxKind.SetAccessorDeclaration,
            SyntaxKind.InitAccessorDeclaration,
            SyntaxKind.AddAccessorDeclaration,
            SyntaxKind.RemoveAccessorDeclaration,
            SyntaxKind.Parameter,
            SyntaxKind.TypeParameter,
            SyntaxKind.ParenthesizedLambdaExpression,
            SyntaxKind.SimpleLambdaExpression,
            SyntaxKind.AnonymousMethodExpression,
            SyntaxKind.InvocationExpression,
            SyntaxKind.Argument,
            SyntaxKind.EqualsValueClause,
            SyntaxKind.NameEquals,
            SyntaxKind.AnonymousObjectMemberDeclarator,
            SyntaxKind.VariableDeclaration,
            SyntaxKind.VariableDeclarator,
            SyntaxKind.ExpressionStatement,
            SyntaxKind.SimpleAssignmentExpression,
            SyntaxKind.AddAssignmentExpression,
            SyntaxKind.SubtractAssignmentExpression,
            SyntaxKind.MultiplyAssignmentExpression,
            SyntaxKind.DivideAssignmentExpression,
            SyntaxKind.ModuloAssignmentExpression,
            SyntaxKind.AndAssignmentExpression,
            SyntaxKind.ExclusiveOrAssignmentExpression,
            SyntaxKind.OrAssignmentExpression,
            SyntaxKind.LeftShiftAssignmentExpression,
            SyntaxKind.RightShiftAssignmentExpression,
            SyntaxKind.CoalesceAssignmentExpression,
            SyntaxKind.UnsignedRightShiftAssignmentExpression,
            SyntaxKind.AddExpression,
            SyntaxKind.SubtractExpression,
            SyntaxKind.MultiplyExpression,
            SyntaxKind.DivideExpression,
            SyntaxKind.ModuloExpression,
            SyntaxKind.LeftShiftExpression,
            SyntaxKind.RightShiftExpression,
            SyntaxKind.UnsignedRightShiftExpression,
            SyntaxKind.LogicalOrExpression,
            SyntaxKind.LogicalAndExpression,
            SyntaxKind.BitwiseOrExpression,
            SyntaxKind.BitwiseAndExpression,
            SyntaxKind.ExclusiveOrExpression,
            SyntaxKind.EqualsExpression,
            SyntaxKind.NotEqualsExpression,
            SyntaxKind.LessThanExpression,
            SyntaxKind.LessThanOrEqualExpression,
            SyntaxKind.GreaterThanExpression,
            SyntaxKind.GreaterThanOrEqualExpression,
            SyntaxKind.IsExpression,
            SyntaxKind.AsExpression,
            SyntaxKind.CoalesceExpression,
            SyntaxKind.AwaitExpression,
            SyntaxKind.ParenthesizedExpression,
#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.
            SyntaxKind.UnsafeExpression,
#pragma warning restore RSEXPERIMENTAL006
            SyntaxKind.CheckedExpression,
            SyntaxKind.UncheckedExpression,
            SyntaxKind.SizeOfExpression,
            SyntaxKind.TypeOfExpression,
            SyntaxKind.DefaultExpression,
            SyntaxKind.MakeRefExpression,
            SyntaxKind.RefTypeExpression,
            SyntaxKind.RefValueExpression,
            SyntaxKind.SimpleMemberAccessExpression,
            SyntaxKind.PointerMemberAccessExpression,
            SyntaxKind.ConditionalAccessExpression,
            SyntaxKind.MemberBindingExpression,
            SyntaxKind.ElementAccessExpression,
            SyntaxKind.BracketedArgumentList,
            SyntaxKind.AnonymousObjectCreationExpression,
            SyntaxKind.ArrayCreationExpression,
            SyntaxKind.ObjectCreationExpression,
            SyntaxKind.ImplicitArrayCreationExpression,
            SyntaxKind.StackAllocArrayCreationExpression,
            SyntaxKind.ImplicitObjectCreationExpression,
            SyntaxKind.ImplicitStackAllocArrayCreationExpression,
            SyntaxKind.WithExpression,
            SyntaxKind.ObjectInitializerExpression,
            SyntaxKind.CollectionInitializerExpression,
            SyntaxKind.ArrayInitializerExpression,
            SyntaxKind.ComplexElementInitializerExpression,
            SyntaxKind.WithInitializerExpression,
            SyntaxKind.CollectionExpression,
            SyntaxKind.SpreadElement,
            SyntaxKind.QueryExpression,
            SyntaxKind.QueryBody,
            SyntaxKind.QueryContinuation,
            SyntaxKind.FromClause,
            SyntaxKind.LetClause,
            SyntaxKind.JoinClause,
            SyntaxKind.JoinIntoClause,
            SyntaxKind.WhereClause,
            SyntaxKind.OrderByClause,
            SyntaxKind.AscendingOrdering,
            SyntaxKind.DescendingOrdering,
            SyntaxKind.SelectClause,
            SyntaxKind.GroupClause,
            SyntaxKind.SwitchExpression,
            SyntaxKind.TupleExpression,
            SyntaxKind.ParenthesizedVariableDesignation,
            SyntaxKind.ConditionalExpression,
            SyntaxKind.IsPatternExpression,
            SyntaxKind.RecursivePattern,
            SyntaxKind.PropertyPatternClause,
            SyntaxKind.PositionalPatternClause,
            SyntaxKind.ListPattern,
            SyntaxKind.Subpattern,
            SyntaxKind.AndPattern,
            SyntaxKind.OrPattern,
            SyntaxKind.ParenthesizedPattern,
            SyntaxKind.Interpolation,
            SyntaxKind.StringLiteralExpression,
            SyntaxKind.Utf8StringLiteralExpression,
            SyntaxKind.InterpolatedStringExpression,
#if ROSLYN_5_12_OR_GREATER
            SyntaxKind.WithElement,
            SyntaxKind.UnionDeclaration,
#endif
        ];

    /// <summary>
    /// Returns original nodes requiring layout changes. Inline spacing is analyzed first; when any owner's gaps
    /// change, layout is analyzed on the spaced snapshot and its owners map back to the analyzed tree, so layout
    /// decisions see normalized gaps. Analysis checks owned layout before children, stopping below a changed owner
    /// while continuing siblings, and an owner nested in another reported owner does not report. FilterSpan prunes
    /// unrelated branches while retaining ancestor context. Trees with parser diagnostics return no owners.
    /// The semantic model of the root's tree classifies static paths first; owners then come from that annotated
    /// snapshot, with the same spans as the analyzed tree.
    /// </summary>
    /// <example>
    /// With default formatting options, returns the inner namespace, not the unchanged outer namespace:
    /// <code>
    /// namespace Outer
    /// {
    ///     namespace Inner { struct S { } }
    /// }
    /// </code>
    /// After applying the formatter, a second analysis returns no owners:
    /// <code>
    /// namespace Outer
    /// {
    ///     namespace Inner
    ///     {
    ///         struct S { }
    ///     }
    /// }
    /// </code>
    /// </example>
    internal static List<SyntaxNode> AnalyzeTree(
        this SyntaxNode root,
        AnalyzerConfigOptions options,
        SemanticModel semanticModel,
        CancellationToken cancellationToken,
        TextSpan? filterSpan = null
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (root.ContainsDiagnostics
            || (
                filterSpan is not null
                && !root.FullSpan.IntersectsWith(filterSpan.Value)
            )
        )
        {
            return [];
        }

        root = root.AnnotateStaticPaths(semanticModel, cancellationToken);

        StructuralHonestyInlineSpacingRewriter spacingAnalysis = new(cancellationToken) { DoAnalysisOnly = true };

        _ = spacingAnalysis.Visit(root);

        if (spacingAnalysis.ChangedOwners.Count == 0)
        {
            StructuralHonestySyntaxRewriter rewriter =
                new(root, options.ToFormattingOptions(), cancellationToken)
                {
                    DoAnalysisOnly = true,
                    FilterSpan = filterSpan
                };

            _ = rewriter.Visit(root);

            return rewriter.DiagnosticOwners;
        }

        // Layout runs on the spaced snapshot; its owners map back to the analyzed tree through the shared token
        // sequence, since spacing changes only trivia.
        SyntaxNode spaced = new StructuralHonestyInlineSpacingRewriter(cancellationToken).Visit(root)!;

        StructuralHonestySyntaxRewriter layoutAnalysis =
            new(spaced, options.ToFormattingOptions(), cancellationToken) { DoAnalysisOnly = true };

        _ = layoutAnalysis.Visit(spaced);

        List<SyntaxNode> owners = [.. spacingAnalysis.ChangedOwners];
        owners.AddRange(layoutAnalysis.DiagnosticOwners.MapToTree(spaced, root));

        return owners.SelectOutermostOwners(filterSpan);
    }

    /// <summary>
    /// Maps nodes of a snapshot that differs from <paramref name="original"/> only in trivia to the original nodes
    /// with the same kind and token range.
    /// </summary>
    /// <example>
    /// A parameter list at <c>(int first, int second)</c> in the spaced snapshot maps to the original list written as
    /// <c>( int first ,int second)</c>.
    /// </example>
    private static IEnumerable<SyntaxNode> MapToTree(
        this List<SyntaxNode> nodes,
        SyntaxNode snapshot,
        SyntaxNode original
    )
    {
        Dictionary<SyntaxToken, int> snapshotIndexes = [];
        int index = 0;

        foreach (SyntaxToken token in snapshot.DescendantTokens())
        {
            snapshotIndexes[token] = index++;
        }

        SyntaxToken[] originalTokens = [.. original.DescendantTokens()];

        foreach (SyntaxNode node in nodes)
        {
            SyntaxToken first = originalTokens[snapshotIndexes[node.GetFirstToken()]];
            SyntaxToken last = originalTokens[snapshotIndexes[node.GetLastToken()]];
            TextSpan span = TextSpan.FromBounds(first.SpanStart, last.Span.End);

            for (SyntaxNode? candidate = first.Parent; candidate is not null; candidate = candidate.Parent)
            {
                if (candidate.Span == span && candidate.RawKind == node.RawKind)
                {
                    yield return candidate;

                    break;
                }
            }
        }
    }

    /// <summary>
    /// Keeps owners within the filter span and drops any owner nested inside another, so a changed owner reports
    /// and its descendants do not.
    /// </summary>
    /// <example>A changed parameter list inside a changed method reports only the method.</example>
    private static List<SyntaxNode> SelectOutermostOwners(this List<SyntaxNode> owners, TextSpan? filterSpan)
    {
        HashSet<SyntaxNode> set = [.. owners];
        List<SyntaxNode> result = [];

        foreach (SyntaxNode owner in owners)
        {
            if ((filterSpan is null || owner.Span.IntersectsWith(filterSpan.Value))
                && !result.Contains(owner)
                && !owner.Ancestors().Any(set.Contains)
            )
            {
                result.Add(owner);
            }
        }

        return result;
    }

    /// <summary>
    /// Returns normalized syntax for the supplied node and its supported descendants.
    /// An unchanged visit normally returns the original node; null is not an unchanged-result sentinel.
    /// The semantic model of the node's tree classifies static paths before formatting.
    /// </summary>
    /// <example>
    /// Fixing the root with default formatting options:
    /// <code>
    /// // Before:
    /// class C
    /// {
    ///     void M() { return; }
    /// }
    /// // After:
    /// class C
    /// {
    ///     void M()
    ///     {
    ///         return;
    ///     }
    /// }
    /// </code>
    /// </example>
    internal static SyntaxNode? Fix(
        this SyntaxNode node,
        AnalyzerConfigOptions options,
        SemanticModel semanticModel,
        CancellationToken cancellationToken
    )
    {
        SyntaxNode annotated = node.AnnotateStaticPaths(semanticModel, cancellationToken);
        StructuralHonestyInlineSpacingRewriter spacing = new(cancellationToken);
        SyntaxNode spaced = spacing.Visit(annotated)!;
        StructuralHonestySyntaxRewriter rewriter = spaced.CreateRewriter(options, cancellationToken);
        SyntaxNode? result = rewriter.Visit(spaced);

        // Annotation alone is not a change: an unchanged visit returns the caller's original node.
        return spacing.ChangesApplied || rewriter.ChangesApplied ? result : node;
    }

    internal static StructuralHonestySyntaxRewriter CreateRewriter(
        this SyntaxNode node,
        AnalyzerConfigOptions options,
        CancellationToken cancellationToken
    )
    {
        FormattingOptions formattingOptions = options.ToFormattingOptions();
        return new StructuralHonestySyntaxRewriter(node.SyntaxTree.GetRoot(), formattingOptions, cancellationToken);
    }

    internal static bool IsSupportedKind(this SyntaxKind kind) => SupportedKinds.Contains(kind);

    internal static bool IsSupportedNode(this SyntaxNode node) => node.Kind().IsSupportedKind();

    internal static SyntaxNode? FindNearestSupportedAncestor(this SyntaxNode? node)
    {
        for (SyntaxNode? current = node; current is not null; current = current.Parent)
        {
            if (current.IsSupportedNode())
            {
                return current;
            }
        }

        return null;
    }
}
