using System.Collections.Immutable;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp;

public static class StructuralHonesty
{
    /// <summary>
    /// Returns <c>true</c> if the node has structural honesty issues.
    /// </summary>
    public static bool Analyze(
        SyntaxNode node,
        AnalyzerConfigOptions options,
        CancellationToken cancellationToken
    )
    {
        StructuralHonestySyntaxRewriter? rewriter = CreateRewriter(node, options, cancellationToken);
        if (rewriter is null)
        {
            return false;
        }

        rewriter.DoAnalysisOnly = true;

        _ = rewriter.Visit(node);

        return rewriter.ChangesRequired;
    }

    /// <summary>
    /// Returns changed node with fixed structural honesty issues.
    /// If the returning node is null, then the node is unchanged.
    /// </summary>
    public static SyntaxNode? Fix(
        SyntaxNode node,
        AnalyzerConfigOptions options,
        CancellationToken cancellationToken
    )
    {
        StructuralHonestySyntaxRewriter? rewriter = CreateRewriter(node, options, cancellationToken);
        return rewriter?.Visit(node);
    }

    public static StructuralHonestySyntaxRewriter? CreateRewriter(
        SyntaxNode node,
        AnalyzerConfigOptions options,
        CancellationToken cancellationToken
    )
    {
        FormattingOptions formattingOptions = options.ToFormattingOptions();
        return new StructuralHonestySyntaxRewriter(node, formattingOptions, cancellationToken);
    }

    public static ImmutableArray<SyntaxKind> SupportedKinds { get; } =
        [
            // Future slices:
            // SyntaxKind.SimpleLambdaExpression,
            // SyntaxKind.ParenthesizedLambdaExpression,
            // SyntaxKind.InvocationExpression,
            // SyntaxKind.AwaitExpression,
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
            SyntaxKind.EqualsValueClause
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
            // SyntaxKind.ClassDeclaration,
            // SyntaxKind.ParenthesizedExpression,
            // SyntaxKind.SimpleMemberAccessExpression,
            // SyntaxKind.ConditionalAccessExpression,
            // SyntaxKind.MemberBindingExpression,
            // SyntaxKind.ArgumentList
        ];
}
