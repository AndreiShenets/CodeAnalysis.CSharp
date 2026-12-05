using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp;

internal static class StructuralHonesty
{
    /// <summary>Routes analysis and fixes through the staged engine while the migration is in progress.</summary>
#pragma warning disable RS1035 // Temporary migration switch, removed with the legacy engine.
    internal static bool UseStagedEngine { get; set; } =
        System.Environment.GetEnvironmentVariable("ASCA_STAGED_ENGINE") == "1";
#pragma warning restore RS1035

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
            SyntaxKind.QualifiedName,
            SyntaxKind.AliasQualifiedName,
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
            SyntaxKind.ArrowExpressionClause,
            SyntaxKind.GetAccessorDeclaration,
            SyntaxKind.SetAccessorDeclaration,
            SyntaxKind.InitAccessorDeclaration,
            SyntaxKind.AddAccessorDeclaration,
            SyntaxKind.RemoveAccessorDeclaration,
            SyntaxKind.UnknownAccessorDeclaration,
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
            SyntaxKind.CharacterLiteralExpression,
            SyntaxKind.NumericLiteralExpression,
            SyntaxKind.TrueLiteralExpression,
            SyntaxKind.FalseLiteralExpression,
            SyntaxKind.NullLiteralExpression,
            SyntaxKind.DefaultLiteralExpression,
            SyntaxKind.ArgListExpression,
            SyntaxKind.InterpolatedStringExpression,
            SyntaxKind.UnaryPlusExpression,
            SyntaxKind.UnaryMinusExpression,
            SyntaxKind.BitwiseNotExpression,
            SyntaxKind.LogicalNotExpression,
            SyntaxKind.PreIncrementExpression,
            SyntaxKind.PreDecrementExpression,
            SyntaxKind.AddressOfExpression,
            SyntaxKind.PointerIndirectionExpression,
            SyntaxKind.IndexExpression,
            SyntaxKind.PostIncrementExpression,
            SyntaxKind.PostDecrementExpression,
            SyntaxKind.SuppressNullableWarningExpression,
            SyntaxKind.CastExpression,
            SyntaxKind.RefExpression,
            SyntaxKind.RangeExpression,
            SyntaxKind.DeclarationExpression,
            SyntaxKind.ThrowExpression,
            SyntaxKind.DeclarationPattern,
            SyntaxKind.VarPattern,
            SyntaxKind.NotPattern,
            SyntaxKind.RelationalPattern,
            SyntaxKind.SlicePattern,
            SyntaxKind.NameColon,
            SyntaxKind.ExpressionColon,
            SyntaxKind.InterpolationAlignmentClause,
            SyntaxKind.Attribute,
            SyntaxKind.AttributeArgumentList,
            SyntaxKind.AttributeArgument,
            SyntaxKind.AttributeTargetSpecifier,
            SyntaxKind.LabeledStatement,
            SyntaxKind.BreakStatement,
            SyntaxKind.ContinueStatement,
            SyntaxKind.GotoStatement,
            SyntaxKind.GotoCaseStatement,
            SyntaxKind.GotoDefaultStatement,
            SyntaxKind.LocalDeclarationStatement,
            SyntaxKind.IfStatement,
            SyntaxKind.ElseClause,
            SyntaxKind.WhileStatement,
            SyntaxKind.DoStatement,
            SyntaxKind.ForStatement,
            SyntaxKind.ForEachStatement,
            SyntaxKind.ForEachVariableStatement,
            SyntaxKind.SwitchStatement,
            SyntaxKind.SwitchSection,
            SyntaxKind.CaseSwitchLabel,
            SyntaxKind.CasePatternSwitchLabel,
            SyntaxKind.DefaultSwitchLabel,
            SyntaxKind.WhenClause,
            SyntaxKind.SwitchExpressionArm,
            SyntaxKind.TryStatement,
            SyntaxKind.CatchClause,
            SyntaxKind.CatchDeclaration,
            SyntaxKind.CatchFilterClause,
            SyntaxKind.FinallyClause,
            SyntaxKind.LockStatement,
            SyntaxKind.UsingStatement,
            SyntaxKind.FixedStatement,
            SyntaxKind.UnsafeStatement,
            SyntaxKind.CheckedStatement,
            SyntaxKind.UncheckedStatement,
            SyntaxKind.ReturnStatement,
            SyntaxKind.ThrowStatement,
            SyntaxKind.YieldReturnStatement,
            SyntaxKind.YieldBreakStatement,
#if ROSLYN_5_12_OR_GREATER
            SyntaxKind.WithElement,
            SyntaxKind.UnionDeclaration,
#endif
            // The following syntax kinds are explicitly decided to be not supported or there is nothing to do in their scope.
            // Documentation comments are protected content; Roslyn's default formatter keeps them verbatim too.
            // SyntaxKind.SingleLineDocumentationCommentTrivia,
            // SyntaxKind.MultiLineDocumentationCommentTrivia,
            // SyntaxKind.XmlElement,
            // SyntaxKind.XmlElementStartTag,
            // SyntaxKind.XmlElementEndTag,
            // SyntaxKind.XmlEmptyElement,
            // SyntaxKind.XmlTextAttribute,
            // SyntaxKind.XmlCrefAttribute,
            // SyntaxKind.XmlNameAttribute,
            // SyntaxKind.XmlName,
            // SyntaxKind.XmlPrefix,
            // SyntaxKind.XmlText,
            // SyntaxKind.XmlCDataSection,
            // SyntaxKind.XmlComment,
            // SyntaxKind.XmlProcessingInstruction,
            // SyntaxKind.TypeCref,
            // SyntaxKind.QualifiedCref,
            // SyntaxKind.NameMemberCref,
            // SyntaxKind.IndexerMemberCref,
            // SyntaxKind.OperatorMemberCref,
            // SyntaxKind.ConversionOperatorMemberCref,
            // SyntaxKind.ExtensionMemberCref,
            // SyntaxKind.CrefParameterList,
            // SyntaxKind.CrefBracketedParameterList,
            // SyntaxKind.CrefParameter,
            // One token: no gaps between own parts; the surrounding gaps belong to the parent.
            // SyntaxKind.IdentifierName,
            // SyntaxKind.PredefinedType,
            // SyntaxKind.ThisExpression,
            // SyntaxKind.BaseExpression,
            // SyntaxKind.FieldExpression,
            // SyntaxKind.OmittedArraySizeExpression,
            // SyntaxKind.OmittedTypeArgument,
            // SyntaxKind.DiscardDesignation,
            // SyntaxKind.DiscardPattern,
            // SyntaxKind.SingleVariableDesignation,
            // SyntaxKind.DefaultConstraint,
            // Nothing to format: a single child, literal text, a directive part or malformed code.
            // SyntaxKind.ConstantPattern,
            // SyntaxKind.TypePattern,
            // SyntaxKind.TypeConstraint,
            // SyntaxKind.InterpolatedStringText,
            // SyntaxKind.LineDirectivePosition,
            // SyntaxKind.IncompleteMember,
            // No gaps of their own: one token, or a single child that a parent places.
            // SyntaxKind.FunctionPointerUnmanagedCallingConvention,
            // SyntaxKind.EmptyStatement,
            // SyntaxKind.ElementBindingExpression,
            // SyntaxKind.ImplicitElementAccess,
            // SyntaxKind.ExpressionElement,
            // SyntaxKind.SimpleBaseType,
            // SyntaxKind.GlobalStatement,
            // A format clause's text, including spaces after its colon, is literal content.
            // SyntaxKind.InterpolationFormatClause,
            // Directives and skipped tokens are protected content.
            // SyntaxKind.BadDirectiveTrivia,
            // SyntaxKind.DefineDirectiveTrivia,
            // SyntaxKind.UndefDirectiveTrivia,
            // SyntaxKind.IfDirectiveTrivia,
            // SyntaxKind.ElifDirectiveTrivia,
            // SyntaxKind.ElseDirectiveTrivia,
            // SyntaxKind.EndIfDirectiveTrivia,
            // SyntaxKind.RegionDirectiveTrivia,
            // SyntaxKind.EndRegionDirectiveTrivia,
            // SyntaxKind.ErrorDirectiveTrivia,
            // SyntaxKind.WarningDirectiveTrivia,
            // SyntaxKind.LineDirectiveTrivia,
            // SyntaxKind.LineSpanDirectiveTrivia,
            // SyntaxKind.PragmaWarningDirectiveTrivia,
            // SyntaxKind.PragmaChecksumDirectiveTrivia,
            // SyntaxKind.ReferenceDirectiveTrivia,
            // SyntaxKind.LoadDirectiveTrivia,
            // SyntaxKind.ShebangDirectiveTrivia,
            // SyntaxKind.IgnoredDirectiveTrivia,
            // SyntaxKind.NullableDirectiveTrivia,
            // SyntaxKind.PreprocessingMessageTrivia,
            // SyntaxKind.SkippedTokensTrivia,
        ];

    /// <summary>
    /// Returns original nodes requiring layout changes. Analysis checks owned layout before children,
    /// stopping below a changed owner while continuing siblings. FilterSpan prunes unrelated branches
    /// while retaining ancestor context. Trees with parser errors return no owners.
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

        if (root.ContainsParserErrors()
            || (
                filterSpan is not null
                && !root.FullSpan.IntersectsWith(filterSpan.Value)
            )
        )
        {
            return [];
        }

        root =
            root.AnnotateStaticPaths(semanticModel, cancellationToken)
                .AnnotateFrozen(semanticModel, cancellationToken);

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
        if (UseStagedEngine)
        {
            List<TextChange> changes =
                Formatting.Engine.StagedFormatter.Format(
                    node,
                    options.ToFormattingOptions(),
                    semanticModel,
                    cancellationToken
                );

            if (changes.Count == 0)
            {
                return node;
            }

            SourceText text = node.SyntaxTree.GetText(cancellationToken).WithChanges(changes);

            return node.SyntaxTree.WithChangedText(text).GetRoot(cancellationToken);
        }

        SyntaxNode annotated =
            node.AnnotateStaticPaths(semanticModel, cancellationToken)
                .AnnotateFrozen(semanticModel, cancellationToken);

        StructuralHonestySyntaxRewriter rewriter = annotated.CreateRewriter(options, cancellationToken);
        SyntaxNode? result = rewriter.Visit(annotated);

        // Annotation alone is not a change: an unchanged visit returns the caller's original node.
        return rewriter.ChangesApplied ? result : node;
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
