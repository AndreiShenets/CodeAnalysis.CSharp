using System.Collections.Immutable;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AndreiShenets.CodeAnalysis.CSharp;

internal static class StructuralHonesty
{
    internal static ImmutableArray<SyntaxKind> ConstraintHeaderHostKinds { get; } =
        [
            SyntaxKind.ClassDeclaration,
            SyntaxKind.StructDeclaration,
            SyntaxKind.InterfaceDeclaration,
            SyntaxKind.RecordDeclaration,
            SyntaxKind.RecordStructDeclaration,
            SyntaxKind.DelegateDeclaration,
            SyntaxKind.ExtensionBlockDeclaration
        ];

    internal static ImmutableArray<SyntaxKind> SupportedKinds { get; } =
        [
            // Do not remove, required for future
            SyntaxKind.MethodDeclaration,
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

    internal static bool IsSupportedNode(this SyntaxNode node) => node.Kind().IsSupportedKind();

    /// <summary>
    /// Identifies declarations whose constraint headers are analyzed separately from their members and bodies.
    /// </summary>
    /// <example>
    /// True for <c>class C&lt;T&gt; where T : class { }</c>; false for <c>class C&lt;T&gt; { }</c>.
    /// False for a constrained method, whose supported declaration already owns the whole formatting scope.
    /// </example>
    internal static bool HasConstraintHeader(this SyntaxNode node) =>
        ConstraintHeaderHostKinds.Contains(node.Kind())
        && node.ChildNodes().Any(static child => child is TypeParameterConstraintClauseSyntax);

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

    /// <summary>
    /// Finds a diagnostic's formatting owner, including header-only hosts, for document-root fix registration.
    /// Does not make header-only declarations full formatting roots.
    /// </summary>
    /// <example>
    /// Starting at the class keyword in <c>class C&lt;T&gt; where T : class { }</c> returns that class.
    /// Starting inside a supported method returns the method before its containing class.
    /// An unconstrained class keyword with no supported ancestor returns null.
    /// </example>
    internal static SyntaxNode? FindNearestFormattingOwner(this SyntaxNode? node)
    {
        for (SyntaxNode? current = node; current is not null; current = current.Parent)
        {
            if (current.IsSupportedNode() || current.HasConstraintHeader())
            {
                return current;
            }
        }

        return null;
    }
}
