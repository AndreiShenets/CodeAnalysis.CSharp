using System.Collections.Immutable;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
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
            SyntaxKind.LocalFunctionStatement,
            SyntaxKind.ParameterList,
            SyntaxKind.TypeParameterList,
            SyntaxKind.TypeParameterConstraintClause,
            SyntaxKind.RecordStructDeclaration,
            SyntaxKind.Block,
            SyntaxKind.RefType,
            SyntaxKind.AttributeList,
            SyntaxKind.CompilationUnit,
            SyntaxKind.EnumDeclaration,
            SyntaxKind.EnumMemberDeclaration,
            SyntaxKind.PropertyDeclaration,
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
    /// Returns whether normalization would change this node or a supported descendant, without applying changes.
    /// Stops after the first required change; malformed syntax follows the rewriter's safety boundary.
    /// </summary>
    /// <example>
    /// Analyzing each root with default formatting options:
    /// <code>
    /// // true:
    /// class C
    /// {
    ///     void M() { return; }
    /// }
    /// // false:
    /// class C
    /// {
    ///     void M()
    ///     {
    ///         return;
    ///     }
    /// }
    /// </code>
    /// </example>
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
        CancellationToken cancellationToken
    )
    {
        FormattingOptions formattingOptions = options.ToFormattingOptions();
        return new StructuralHonestySyntaxRewriter(node.SyntaxTree.GetRoot(), formattingOptions, cancellationToken);
    }

    internal static bool IsSupportedKind(this SyntaxKind kind) => SupportedKinds.Contains(kind);

    /// <summary>
    /// Selects ordinary formatting owners and attributed-only hosts for diagnostic discovery and absorption.
    /// Registering a host kind does not grant ownership when its attribute sequence is absent.
    /// </summary>
    /// <example>An attributed field is supported; a field without attributes remains traversable but is not an owner.</example>
    internal static bool IsSupportedNode(this SyntaxNode node) =>
        node.Kind() switch
        {
            SyntaxKind.CompilationUnit or SyntaxKind.EnumDeclaration or SyntaxKind.EnumMemberDeclaration
                or SyntaxKind.PropertyDeclaration or SyntaxKind.IndexerDeclaration or SyntaxKind.EventDeclaration
                or SyntaxKind.EventFieldDeclaration or SyntaxKind.FieldDeclaration or SyntaxKind.DestructorDeclaration
                or SyntaxKind.OperatorDeclaration or SyntaxKind.ConversionOperatorDeclaration
                or SyntaxKind.GetAccessorDeclaration or SyntaxKind.SetAccessorDeclaration or SyntaxKind.InitAccessorDeclaration
                or SyntaxKind.AddAccessorDeclaration or SyntaxKind.RemoveAccessorDeclaration
                or SyntaxKind.Parameter or SyntaxKind.TypeParameter or SyntaxKind.ParenthesizedLambdaExpression =>
                node.GetAttributeLists().Count > 0,
            _ => node.Kind().IsSupportedKind()
        };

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
