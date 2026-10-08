using System.Collections.Immutable;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp;

internal static class StructuralHonesty
{
    internal static ImmutableArray<SyntaxKind> SupportedKinds { get; } =
        [
            // Do not remove, required for future
            SyntaxKind.MethodDeclaration,
            SyntaxKind.ParameterList,
            SyntaxKind.Block,
            // TODO: Specify RefType formatting in a future slice with its own VisitRefType path.
            // SyntaxKind.RefType,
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
            // SyntaxKind.ArgumentList,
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
    /// Returns <c>true</c> if the node has structural honesty issues.
    /// </summary>
    internal static bool Analyze(
        this SyntaxNode node,
        AnalyzerConfigOptions options,
        CancellationToken cancellationToken
    )
    {
        StructuralHonestySyntaxRewriter rewriter = node.CreateRewriter(options, cancellationToken);

        rewriter.DoAnalysisOnly = true;

        _ = rewriter.Visit(node);

        return rewriter.ChangesApplied;
    }

    /// <summary>
    /// Returns changed node with fixed structural honesty issues.
    /// If the returning node is null, then the node is unchanged.
    /// </summary>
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
        CancellationToken cancellationToken
    )
    {
        FormattingOptions formattingOptions = options.ToFormattingOptions();
        return new StructuralHonestySyntaxRewriter(node.SyntaxTree.GetRoot(), formattingOptions, cancellationToken);
    }

    internal static bool IsSupportedKind(this SyntaxKind kind) => SupportedKinds.Contains(kind);

    internal static bool IsSupportedNode(this SyntaxNode node) =>
        node is BlockSyntax ? node.Parent is MethodDeclarationSyntax : ((SyntaxKind)node.RawKind).IsSupportedKind();

    internal static bool HasSupportedAncestor(this SyntaxNode node)
    {
        for (SyntaxNode? parent = node.Parent; parent is not null; parent = parent.Parent)
        {
            if (parent.IsSupportedNode())
            {
                return true;
            }
        }

        return false;
    }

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
