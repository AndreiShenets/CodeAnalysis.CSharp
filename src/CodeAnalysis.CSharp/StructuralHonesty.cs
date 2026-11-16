using System.Collections.Generic;
using System.Collections.Immutable;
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
            // Do not remove, required for future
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
            SyntaxKind.TypeArgumentList,
            SyntaxKind.TypeParameterConstraintClause,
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
            // SyntaxKind.QueryExpression,
            SyntaxKind.SwitchExpression,
            // SyntaxKind.TupleExpression,
            // SyntaxKind.ConditionalExpression,
            // SyntaxKind.MultiLineRawStringLiteralToken,
            // SyntaxKind.InterpolatedStringExpression,
        ];

    /// <summary>
    /// Returns original nodes requiring layout changes. Analysis checks owned layout before children,
    /// stopping below a changed owner while continuing siblings. FilterSpan prunes unrelated branches
    /// while retaining ancestor context. Trees with parser diagnostics return no owners.
    /// A supplied semantic model classifies static paths first; owners then come from that annotated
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
        CancellationToken cancellationToken,
        TextSpan? filterSpan = null,
        SemanticModel? semanticModel = null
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

        if (semanticModel is not null)
        {
            root = StaticPathClassification.AnnotateStaticPaths(root, semanticModel, cancellationToken);
        }

        StructuralHonestySyntaxRewriter rewriter =
            new(root, options.ToFormattingOptions(), cancellationToken)
            {
                DoAnalysisOnly = true,
                FilterSpan = filterSpan
            };

        _ = rewriter.Visit(root);

        return rewriter.DiagnosticOwners;
    }

    /// <summary>
    /// Returns normalized syntax for the supplied node and its supported descendants.
    /// An unchanged visit normally returns the original node; null is not an unchanged-result sentinel.
    /// A supplied semantic model for the node's tree classifies static paths before formatting.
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
        CancellationToken cancellationToken,
        SemanticModel? semanticModel = null
    )
    {
        if (semanticModel is not null)
        {
            SyntaxNode annotated = StaticPathClassification.AnnotateStaticPaths(node, semanticModel, cancellationToken);

            if (!ReferenceEquals(annotated, node))
            {
                StructuralHonestySyntaxRewriter annotatedRewriter = annotated.CreateRewriter(options, cancellationToken);
                SyntaxNode? result = annotatedRewriter.Visit(annotated);

                return annotatedRewriter.ChangesApplied ? result : node;
            }
        }

        StructuralHonestySyntaxRewriter rewriter = node.CreateRewriter(options, cancellationToken);
        return rewriter.Visit(node);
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
