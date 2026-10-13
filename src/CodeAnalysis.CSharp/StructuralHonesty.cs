using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp;

internal static class StructuralHonesty
{
    internal static ImmutableArray<SyntaxKind> SupportedKinds { get; } =
        [
            // Do not remove, required for future
            SyntaxKind.MethodDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.DelegateDeclaration,
            SyntaxKind.ExtensionBlockDeclaration,
            SyntaxKind.ConstructorDeclaration,
            SyntaxKind.BaseConstructorInitializer,
            SyntaxKind.ThisConstructorInitializer,
            SyntaxKind.ArgumentList,
            SyntaxKind.LocalFunctionStatement,
            SyntaxKind.ParameterList,
            SyntaxKind.TypeParameterList,
            SyntaxKind.TypeParameterConstraintClause,
            SyntaxKind.Block,
            SyntaxKind.RefType,
            // SyntaxKind.SimpleLambdaExpression,
            // SyntaxKind.ParenthesizedLambdaExpression,
            // SyntaxKind.EqualsValueClause,
            // SyntaxKind.SimpleAssignmentExpression,
            // SyntaxKind.AddAssignmentExpression,
            // SyntaxKind.SubtractAssignmentExpression,
            // SyntaxKind.MultiplyAssignmentExpression,
            // SyntaxKind.DivideAssignmentExpression,
            // SyntaxKind.ModuloAssignmentExpression,
            // SyntaxKind.AndAssignmentExpression,
            // SyntaxKind.ExclusiveOrAssignmentExpression,
            // SyntaxKind.OrAssignmentExpression,
            // SyntaxKind.LeftShiftAssignmentExpression,
            // SyntaxKind.RightShiftAssignmentExpression,
            // SyntaxKind.CoalesceAssignmentExpression,
            // SyntaxKind.UnsignedRightShiftAssignmentExpression,
            // SyntaxKind.AwaitExpression,
            // SyntaxKind.InvocationExpression,
            // SyntaxKind.Argument,
            // SyntaxKind.ClassDeclaration,
            // SyntaxKind.ParenthesizedExpression,
            // SyntaxKind.SimpleMemberAccessExpression,
            // SyntaxKind.ConditionalAccessExpression,
            // SyntaxKind.MemberBindingExpression,
            // SyntaxKind.AnonymousObjectCreationExpression,
            // SyntaxKind.ArrayCreationExpression,
            // SyntaxKind.ObjectCreationExpression,
            // SyntaxKind.ImplicitArrayCreationExpression,
            // SyntaxKind.StackAllocArrayCreationExpression,
            // SyntaxKind.ImplicitObjectCreationExpression,
            // SyntaxKind.ImplicitStackAllocArrayCreationExpression,
            // SyntaxKind.WithInitializerExpression,
            // SyntaxKind.AnonymousMethodExpression,
            // SyntaxKind.QueryExpression,
            // SyntaxKind.SwitchExpression,
            // SyntaxKind.TupleExpression,
            // SyntaxKind.ConditionalExpression,
            // SyntaxKind.MultiLineRawStringLiteralToken,
            // SyntaxKind.InterpolatedStringExpression,
        ];

    /// <summary>
    /// Runs the same complete normalization as fixing and returns the original locations of changed diagnostic owners.
    /// Stable annotations survive parent replacements and revisits; rewritten spans never become source diagnostics.
    /// Malformed syntax follows the rewriter's safety boundary. The source tree remains unchanged.
    /// </summary>
    /// <example>
    /// Analyzing each document with default formatting options:
    /// <code>
    /// // One location, on M:
    /// class C
    /// {
    ///     void M() { return; }
    /// }
    /// // No locations:
    /// class C
    /// {
    ///     void M()
    ///     {
    ///         return;
    ///     }
    /// }
    /// </code>
    /// </example>
    internal static ImmutableArray<Location> Analyze(
        this SyntaxNode node,
        AnalyzerConfigOptions options,
        CancellationToken cancellationToken
    )
    {
        const string AnnotationKind = "StructuralHonestyDiagnosticOwner";
        Dictionary<SyntaxNode, SyntaxAnnotation> annotations =
            node.DescendantNodesAndSelf()
                .Where(static candidate => candidate.IsSupportedNode())
                .ToDictionary(static candidate => candidate, _ => new SyntaxAnnotation(AnnotationKind));

        Dictionary<SyntaxAnnotation, Location> locations =
            annotations.ToDictionary(static pair => pair.Value, static pair => pair.Key.GetLocation());

        SyntaxNode annotated =
            node.ReplaceNodes(
                annotations.Keys,
                (original, current) => current.WithAdditionalAnnotations(annotations[original])
            );

        HashSet<SyntaxAnnotation> changedOwners = new();
        StructuralHonestySyntaxRewriter rewriter =
            annotated.CreateRewriter(
                options,
                cancellationToken,
                owner => changedOwners.Add(owner.GetAnnotations(AnnotationKind).Single())
            );

        _ = rewriter.Visit(annotated);

        return changedOwners.Select(owner => locations[owner]).ToImmutableArray();
    }

    /// <summary>
    /// Returns normalized syntax for the supplied node and its supported descendants.
    /// An unchanged visit normally returns the original node; null is not an unchanged-result sentinel.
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
        CancellationToken cancellationToken
    )
    {
        StructuralHonestySyntaxRewriter rewriter = node.CreateRewriter(options, cancellationToken);
        return rewriter.Visit(node);
    }

    internal static StructuralHonestySyntaxRewriter CreateRewriter(
        this SyntaxNode node,
        AnalyzerConfigOptions options,
        CancellationToken cancellationToken,
        Action<SyntaxNode>? reportChange = null
    )
    {
        FormattingOptions formattingOptions = options.ToFormattingOptions();
        return new StructuralHonestySyntaxRewriter(node.SyntaxTree.GetRoot(), formattingOptions, cancellationToken, reportChange);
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
