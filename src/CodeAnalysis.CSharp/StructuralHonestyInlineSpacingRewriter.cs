using System;
using System.Collections.Generic;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp;

/// <summary>
/// Applies every supported owner's inline spacing before layout, so joins, multiline classification, alignment and
/// width all see the normalized gaps. Each owner sets only the gaps between its direct parts, so owners are
/// independent and the visiting order does not matter. Analysis records the original owners whose gaps would change
/// and returns syntax unchanged.
/// </summary>
/// <example>
/// <code>
/// // Before:
/// void M( int first ,int second) { }
/// // After this pass (layout runs next):
/// void M(int first, int second) { }
/// </code>
/// </example>
internal sealed class StructuralHonestyInlineSpacingRewriter : CSharpSyntaxRewriter
{
    private readonly CancellationToken _cancellationToken;

    internal StructuralHonestyInlineSpacingRewriter(CancellationToken cancellationToken)
    {
        _cancellationToken = cancellationToken;
    }

    internal bool DoAnalysisOnly { get; init; }
    internal bool ChangesApplied { get; private set; }
    internal List<SyntaxNode> ChangedOwners { get; } = [];

    public override SyntaxNode? Visit(SyntaxNode? node)
    {
        _cancellationToken.ThrowIfCancellationRequested();

        return node is null || node.ContainsDiagnostics
            ? node
            : base.Visit(node);
    }

    // Spacing belongs to owners; tokens and trivia need no traversal.
    public override SyntaxToken VisitToken(SyntaxToken token) => token;

    public override SyntaxNode VisitAccessorDeclaration(AccessorDeclarationSyntax node) =>
        Normalize(
            (AccessorDeclarationSyntax)base.VisitAccessorDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitAccessorList(AccessorListSyntax node) =>
        Normalize(
            (AccessorListSyntax)base.VisitAccessorList(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitAliasQualifiedName(AliasQualifiedNameSyntax node) =>
        Normalize(
            (AliasQualifiedNameSyntax)base.VisitAliasQualifiedName(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitAllowsConstraintClause(AllowsConstraintClauseSyntax node) =>
        Normalize(
            (AllowsConstraintClauseSyntax)base.VisitAllowsConstraintClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitAnonymousMethodExpression(AnonymousMethodExpressionSyntax node) =>
        Normalize(
            (AnonymousMethodExpressionSyntax)base.VisitAnonymousMethodExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitAnonymousObjectCreationExpression(AnonymousObjectCreationExpressionSyntax node) =>
        Normalize(
            (AnonymousObjectCreationExpressionSyntax)base.VisitAnonymousObjectCreationExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitAnonymousObjectMemberDeclarator(AnonymousObjectMemberDeclaratorSyntax node) =>
        Normalize(
            (AnonymousObjectMemberDeclaratorSyntax)base.VisitAnonymousObjectMemberDeclarator(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitArgument(ArgumentSyntax node) =>
        Normalize(
            (ArgumentSyntax)base.VisitArgument(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitArgumentList(ArgumentListSyntax node) =>
        Normalize(
            (ArgumentListSyntax)base.VisitArgumentList(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitArrayCreationExpression(ArrayCreationExpressionSyntax node) =>
        Normalize(
            (ArrayCreationExpressionSyntax)base.VisitArrayCreationExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitArrayRankSpecifier(ArrayRankSpecifierSyntax node) =>
        Normalize(
            (ArrayRankSpecifierSyntax)base.VisitArrayRankSpecifier(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitArrayType(ArrayTypeSyntax node) =>
        Normalize(
            (ArrayTypeSyntax)base.VisitArrayType(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitArrowExpressionClause(ArrowExpressionClauseSyntax node) =>
        Normalize(
            (ArrowExpressionClauseSyntax)base.VisitArrowExpressionClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitAssignmentExpression(AssignmentExpressionSyntax node) =>
        Normalize(
            (AssignmentExpressionSyntax)base.VisitAssignmentExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitAttributeList(AttributeListSyntax node) =>
        Normalize(
            (AttributeListSyntax)base.VisitAttributeList(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitAwaitExpression(AwaitExpressionSyntax node) =>
        Normalize(
            (AwaitExpressionSyntax)base.VisitAwaitExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitBaseList(BaseListSyntax node) =>
        Normalize(
            (BaseListSyntax)base.VisitBaseList(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitBinaryExpression(BinaryExpressionSyntax node) =>
        Normalize(
            (BinaryExpressionSyntax)base.VisitBinaryExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitBinaryPattern(BinaryPatternSyntax node) =>
        Normalize(
            (BinaryPatternSyntax)base.VisitBinaryPattern(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitBlock(BlockSyntax node) =>
        Normalize(
            (BlockSyntax)base.VisitBlock(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitBracketedArgumentList(BracketedArgumentListSyntax node) =>
        Normalize(
            (BracketedArgumentListSyntax)base.VisitBracketedArgumentList(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitBracketedParameterList(BracketedParameterListSyntax node) =>
        Normalize(
            (BracketedParameterListSyntax)base.VisitBracketedParameterList(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitCasePatternSwitchLabel(CasePatternSwitchLabelSyntax node) =>
        Normalize(
            (CasePatternSwitchLabelSyntax)base.VisitCasePatternSwitchLabel(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitCaseSwitchLabel(CaseSwitchLabelSyntax node) =>
        Normalize(
            (CaseSwitchLabelSyntax)base.VisitCaseSwitchLabel(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitCatchClause(CatchClauseSyntax node) =>
        Normalize(
            (CatchClauseSyntax)base.VisitCatchClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitCatchDeclaration(CatchDeclarationSyntax node) =>
        Normalize(
            (CatchDeclarationSyntax)base.VisitCatchDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitCatchFilterClause(CatchFilterClauseSyntax node) =>
        Normalize(
            (CatchFilterClauseSyntax)base.VisitCatchFilterClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitCheckedExpression(CheckedExpressionSyntax node) =>
        Normalize(
            (CheckedExpressionSyntax)base.VisitCheckedExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitCheckedStatement(CheckedStatementSyntax node) =>
        Normalize(
            (CheckedStatementSyntax)base.VisitCheckedStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitClassDeclaration(ClassDeclarationSyntax node) =>
        Normalize(
            (ClassDeclarationSyntax)base.VisitClassDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitClassOrStructConstraint(ClassOrStructConstraintSyntax node) =>
        Normalize(
            (ClassOrStructConstraintSyntax)base.VisitClassOrStructConstraint(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitCollectionExpression(CollectionExpressionSyntax node) =>
        Normalize(
            (CollectionExpressionSyntax)base.VisitCollectionExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitCompilationUnit(CompilationUnitSyntax node) =>
        Normalize(
            (CompilationUnitSyntax)base.VisitCompilationUnit(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitConditionalAccessExpression(ConditionalAccessExpressionSyntax node) =>
        Normalize(
            (ConditionalAccessExpressionSyntax)base.VisitConditionalAccessExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitConditionalExpression(ConditionalExpressionSyntax node) =>
        Normalize(
            (ConditionalExpressionSyntax)base.VisitConditionalExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitConstructorConstraint(ConstructorConstraintSyntax node) =>
        Normalize(
            (ConstructorConstraintSyntax)base.VisitConstructorConstraint(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitConstructorDeclaration(ConstructorDeclarationSyntax node) =>
        Normalize(
            (ConstructorDeclarationSyntax)base.VisitConstructorDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitConstructorInitializer(ConstructorInitializerSyntax node) =>
        Normalize(
            (ConstructorInitializerSyntax)base.VisitConstructorInitializer(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitConversionOperatorDeclaration(ConversionOperatorDeclarationSyntax node) =>
        Normalize(
            (ConversionOperatorDeclarationSyntax)base.VisitConversionOperatorDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitDefaultExpression(DefaultExpressionSyntax node) =>
        Normalize(
            (DefaultExpressionSyntax)base.VisitDefaultExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitDefaultSwitchLabel(DefaultSwitchLabelSyntax node) =>
        Normalize(
            (DefaultSwitchLabelSyntax)base.VisitDefaultSwitchLabel(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitDelegateDeclaration(DelegateDeclarationSyntax node) =>
        Normalize(
            (DelegateDeclarationSyntax)base.VisitDelegateDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitDestructorDeclaration(DestructorDeclarationSyntax node) =>
        Normalize(
            (DestructorDeclarationSyntax)base.VisitDestructorDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitDoStatement(DoStatementSyntax node) =>
        Normalize(
            (DoStatementSyntax)base.VisitDoStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitElementAccessExpression(ElementAccessExpressionSyntax node) =>
        Normalize(
            (ElementAccessExpressionSyntax)base.VisitElementAccessExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitElseClause(ElseClauseSyntax node) =>
        Normalize(
            (ElseClauseSyntax)base.VisitElseClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitEnumDeclaration(EnumDeclarationSyntax node) =>
        Normalize(
            (EnumDeclarationSyntax)base.VisitEnumDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitEnumMemberDeclaration(EnumMemberDeclarationSyntax node) =>
        Normalize(
            (EnumMemberDeclarationSyntax)base.VisitEnumMemberDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitEqualsValueClause(EqualsValueClauseSyntax node) =>
        Normalize(
            (EqualsValueClauseSyntax)base.VisitEqualsValueClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitEventDeclaration(EventDeclarationSyntax node) =>
        Normalize(
            (EventDeclarationSyntax)base.VisitEventDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitEventFieldDeclaration(EventFieldDeclarationSyntax node) =>
        Normalize(
            (EventFieldDeclarationSyntax)base.VisitEventFieldDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitExplicitInterfaceSpecifier(ExplicitInterfaceSpecifierSyntax node) =>
        Normalize(
            (ExplicitInterfaceSpecifierSyntax)base.VisitExplicitInterfaceSpecifier(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitExpressionStatement(ExpressionStatementSyntax node) =>
        Normalize(
            (ExpressionStatementSyntax)base.VisitExpressionStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitExtensionBlockDeclaration(ExtensionBlockDeclarationSyntax node) =>
        Normalize(
            (ExtensionBlockDeclarationSyntax)base.VisitExtensionBlockDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitExternAliasDirective(ExternAliasDirectiveSyntax node) =>
        Normalize(
            (ExternAliasDirectiveSyntax)base.VisitExternAliasDirective(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitFieldDeclaration(FieldDeclarationSyntax node) =>
        Normalize(
            (FieldDeclarationSyntax)base.VisitFieldDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitFileScopedNamespaceDeclaration(FileScopedNamespaceDeclarationSyntax node) =>
        Normalize(
            (FileScopedNamespaceDeclarationSyntax)base.VisitFileScopedNamespaceDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitFinallyClause(FinallyClauseSyntax node) =>
        Normalize(
            (FinallyClauseSyntax)base.VisitFinallyClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitFixedStatement(FixedStatementSyntax node) =>
        Normalize(
            (FixedStatementSyntax)base.VisitFixedStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitForEachStatement(ForEachStatementSyntax node) =>
        Normalize(
            (ForEachStatementSyntax)base.VisitForEachStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitForEachVariableStatement(ForEachVariableStatementSyntax node) =>
        Normalize(
            (ForEachVariableStatementSyntax)base.VisitForEachVariableStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitForStatement(ForStatementSyntax node) =>
        Normalize(
            (ForStatementSyntax)base.VisitForStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitFromClause(FromClauseSyntax node) =>
        Normalize(
            (FromClauseSyntax)base.VisitFromClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitFunctionPointerCallingConvention(FunctionPointerCallingConventionSyntax node) =>
        Normalize(
            (FunctionPointerCallingConventionSyntax)base.VisitFunctionPointerCallingConvention(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitFunctionPointerParameter(FunctionPointerParameterSyntax node) =>
        Normalize(
            (FunctionPointerParameterSyntax)base.VisitFunctionPointerParameter(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitFunctionPointerParameterList(FunctionPointerParameterListSyntax node) =>
        Normalize(
            (FunctionPointerParameterListSyntax)base.VisitFunctionPointerParameterList(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitFunctionPointerType(FunctionPointerTypeSyntax node) =>
        Normalize(
            (FunctionPointerTypeSyntax)base.VisitFunctionPointerType(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitFunctionPointerUnmanagedCallingConventionList(FunctionPointerUnmanagedCallingConventionListSyntax node) =>
        Normalize(
            (FunctionPointerUnmanagedCallingConventionListSyntax)base.VisitFunctionPointerUnmanagedCallingConventionList(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitGenericName(GenericNameSyntax node) =>
        Normalize(
            (GenericNameSyntax)base.VisitGenericName(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitGroupClause(GroupClauseSyntax node) =>
        Normalize(
            (GroupClauseSyntax)base.VisitGroupClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitIfStatement(IfStatementSyntax node) =>
        Normalize(
            (IfStatementSyntax)base.VisitIfStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitImplicitArrayCreationExpression(ImplicitArrayCreationExpressionSyntax node) =>
        Normalize(
            (ImplicitArrayCreationExpressionSyntax)base.VisitImplicitArrayCreationExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitImplicitObjectCreationExpression(ImplicitObjectCreationExpressionSyntax node) =>
        Normalize(
            (ImplicitObjectCreationExpressionSyntax)base.VisitImplicitObjectCreationExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitImplicitStackAllocArrayCreationExpression(ImplicitStackAllocArrayCreationExpressionSyntax node) =>
        Normalize(
            (ImplicitStackAllocArrayCreationExpressionSyntax)base.VisitImplicitStackAllocArrayCreationExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitIndexerDeclaration(IndexerDeclarationSyntax node) =>
        Normalize(
            (IndexerDeclarationSyntax)base.VisitIndexerDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitInitializerExpression(InitializerExpressionSyntax node) =>
        Normalize(
            (InitializerExpressionSyntax)base.VisitInitializerExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitInterfaceDeclaration(InterfaceDeclarationSyntax node) =>
        Normalize(
            (InterfaceDeclarationSyntax)base.VisitInterfaceDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitInterpolatedStringExpression(InterpolatedStringExpressionSyntax node) =>
        Normalize(
            (InterpolatedStringExpressionSyntax)base.VisitInterpolatedStringExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitInterpolation(InterpolationSyntax node) =>
        Normalize(
            (InterpolationSyntax)base.VisitInterpolation(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitInvocationExpression(InvocationExpressionSyntax node) =>
        Normalize(
            (InvocationExpressionSyntax)base.VisitInvocationExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitIsPatternExpression(IsPatternExpressionSyntax node) =>
        Normalize(
            (IsPatternExpressionSyntax)base.VisitIsPatternExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitJoinClause(JoinClauseSyntax node) =>
        Normalize(
            (JoinClauseSyntax)base.VisitJoinClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitJoinIntoClause(JoinIntoClauseSyntax node) =>
        Normalize(
            (JoinIntoClauseSyntax)base.VisitJoinIntoClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitLetClause(LetClauseSyntax node) =>
        Normalize(
            (LetClauseSyntax)base.VisitLetClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitListPattern(ListPatternSyntax node) =>
        Normalize(
            (ListPatternSyntax)base.VisitListPattern(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitLiteralExpression(LiteralExpressionSyntax node) =>
        Normalize(
            (LiteralExpressionSyntax)base.VisitLiteralExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitLocalDeclarationStatement(LocalDeclarationStatementSyntax node) =>
        Normalize(
            (LocalDeclarationStatementSyntax)base.VisitLocalDeclarationStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitLocalFunctionStatement(LocalFunctionStatementSyntax node) =>
        Normalize(
            (LocalFunctionStatementSyntax)base.VisitLocalFunctionStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitLockStatement(LockStatementSyntax node) =>
        Normalize(
            (LockStatementSyntax)base.VisitLockStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitMakeRefExpression(MakeRefExpressionSyntax node) =>
        Normalize(
            (MakeRefExpressionSyntax)base.VisitMakeRefExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitMemberAccessExpression(MemberAccessExpressionSyntax node) =>
        Normalize(
            (MemberAccessExpressionSyntax)base.VisitMemberAccessExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitMemberBindingExpression(MemberBindingExpressionSyntax node) =>
        Normalize(
            (MemberBindingExpressionSyntax)base.VisitMemberBindingExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitMethodDeclaration(MethodDeclarationSyntax node) =>
        Normalize(
            (MethodDeclarationSyntax)base.VisitMethodDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitNameEquals(NameEqualsSyntax node) =>
        Normalize(
            (NameEqualsSyntax)base.VisitNameEquals(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitNamespaceDeclaration(NamespaceDeclarationSyntax node) =>
        Normalize(
            (NamespaceDeclarationSyntax)base.VisitNamespaceDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitNullableType(NullableTypeSyntax node) =>
        Normalize(
            (NullableTypeSyntax)base.VisitNullableType(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitObjectCreationExpression(ObjectCreationExpressionSyntax node) =>
        Normalize(
            (ObjectCreationExpressionSyntax)base.VisitObjectCreationExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitOperatorDeclaration(OperatorDeclarationSyntax node) =>
        Normalize(
            (OperatorDeclarationSyntax)base.VisitOperatorDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitOrderByClause(OrderByClauseSyntax node) =>
        Normalize(
            (OrderByClauseSyntax)base.VisitOrderByClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitOrdering(OrderingSyntax node) =>
        Normalize(
            (OrderingSyntax)base.VisitOrdering(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitParameter(ParameterSyntax node) =>
        Normalize(
            (ParameterSyntax)base.VisitParameter(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitParameterList(ParameterListSyntax node) =>
        Normalize(
            (ParameterListSyntax)base.VisitParameterList(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitParenthesizedExpression(ParenthesizedExpressionSyntax node) =>
        Normalize(
            (ParenthesizedExpressionSyntax)base.VisitParenthesizedExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitParenthesizedLambdaExpression(ParenthesizedLambdaExpressionSyntax node) =>
        Normalize(
            (ParenthesizedLambdaExpressionSyntax)base.VisitParenthesizedLambdaExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitParenthesizedPattern(ParenthesizedPatternSyntax node) =>
        Normalize(
            (ParenthesizedPatternSyntax)base.VisitParenthesizedPattern(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitParenthesizedVariableDesignation(ParenthesizedVariableDesignationSyntax node) =>
        Normalize(
            (ParenthesizedVariableDesignationSyntax)base.VisitParenthesizedVariableDesignation(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitPointerType(PointerTypeSyntax node) =>
        Normalize(
            (PointerTypeSyntax)base.VisitPointerType(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitPositionalPatternClause(PositionalPatternClauseSyntax node) =>
        Normalize(
            (PositionalPatternClauseSyntax)base.VisitPositionalPatternClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitPrimaryConstructorBaseType(PrimaryConstructorBaseTypeSyntax node) =>
        Normalize(
            (PrimaryConstructorBaseTypeSyntax)base.VisitPrimaryConstructorBaseType(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitPropertyDeclaration(PropertyDeclarationSyntax node) =>
        Normalize(
            (PropertyDeclarationSyntax)base.VisitPropertyDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitPropertyPatternClause(PropertyPatternClauseSyntax node) =>
        Normalize(
            (PropertyPatternClauseSyntax)base.VisitPropertyPatternClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitQualifiedName(QualifiedNameSyntax node) =>
        Normalize(
            (QualifiedNameSyntax)base.VisitQualifiedName(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitQueryBody(QueryBodySyntax node) =>
        Normalize(
            (QueryBodySyntax)base.VisitQueryBody(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitQueryContinuation(QueryContinuationSyntax node) =>
        Normalize(
            (QueryContinuationSyntax)base.VisitQueryContinuation(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitQueryExpression(QueryExpressionSyntax node) =>
        Normalize(
            (QueryExpressionSyntax)base.VisitQueryExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitRecordDeclaration(RecordDeclarationSyntax node) =>
        Normalize(
            (RecordDeclarationSyntax)base.VisitRecordDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitRecursivePattern(RecursivePatternSyntax node) =>
        Normalize(
            (RecursivePatternSyntax)base.VisitRecursivePattern(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitRefStructConstraint(RefStructConstraintSyntax node) =>
        Normalize(
            (RefStructConstraintSyntax)base.VisitRefStructConstraint(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitRefType(RefTypeSyntax node) =>
        Normalize(
            (RefTypeSyntax)base.VisitRefType(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitRefTypeExpression(RefTypeExpressionSyntax node) =>
        Normalize(
            (RefTypeExpressionSyntax)base.VisitRefTypeExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitRefValueExpression(RefValueExpressionSyntax node) =>
        Normalize(
            (RefValueExpressionSyntax)base.VisitRefValueExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitReturnStatement(ReturnStatementSyntax node) =>
        Normalize(
            (ReturnStatementSyntax)base.VisitReturnStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitScopedType(ScopedTypeSyntax node) =>
        Normalize(
            (ScopedTypeSyntax)base.VisitScopedType(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitSelectClause(SelectClauseSyntax node) =>
        Normalize(
            (SelectClauseSyntax)base.VisitSelectClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitSimpleLambdaExpression(SimpleLambdaExpressionSyntax node) =>
        Normalize(
            (SimpleLambdaExpressionSyntax)base.VisitSimpleLambdaExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitSizeOfExpression(SizeOfExpressionSyntax node) =>
        Normalize(
            (SizeOfExpressionSyntax)base.VisitSizeOfExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitSpreadElement(SpreadElementSyntax node) =>
        Normalize(
            (SpreadElementSyntax)base.VisitSpreadElement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitStackAllocArrayCreationExpression(StackAllocArrayCreationExpressionSyntax node) =>
        Normalize(
            (StackAllocArrayCreationExpressionSyntax)base.VisitStackAllocArrayCreationExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitStructDeclaration(StructDeclarationSyntax node) =>
        Normalize(
            (StructDeclarationSyntax)base.VisitStructDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitSubpattern(SubpatternSyntax node) =>
        Normalize(
            (SubpatternSyntax)base.VisitSubpattern(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitSwitchExpression(SwitchExpressionSyntax node) =>
        Normalize(
            (SwitchExpressionSyntax)base.VisitSwitchExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitSwitchExpressionArm(SwitchExpressionArmSyntax node) =>
        Normalize(
            (SwitchExpressionArmSyntax)base.VisitSwitchExpressionArm(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitSwitchSection(SwitchSectionSyntax node) =>
        Normalize(
            (SwitchSectionSyntax)base.VisitSwitchSection(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitSwitchStatement(SwitchStatementSyntax node) =>
        Normalize(
            (SwitchStatementSyntax)base.VisitSwitchStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitThrowStatement(ThrowStatementSyntax node) =>
        Normalize(
            (ThrowStatementSyntax)base.VisitThrowStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitTryStatement(TryStatementSyntax node) =>
        Normalize(
            (TryStatementSyntax)base.VisitTryStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitTupleElement(TupleElementSyntax node) =>
        Normalize(
            (TupleElementSyntax)base.VisitTupleElement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitTupleExpression(TupleExpressionSyntax node) =>
        Normalize(
            (TupleExpressionSyntax)base.VisitTupleExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitTupleType(TupleTypeSyntax node) =>
        Normalize(
            (TupleTypeSyntax)base.VisitTupleType(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitTypeArgumentList(TypeArgumentListSyntax node) =>
        Normalize(
            (TypeArgumentListSyntax)base.VisitTypeArgumentList(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitTypeOfExpression(TypeOfExpressionSyntax node) =>
        Normalize(
            (TypeOfExpressionSyntax)base.VisitTypeOfExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitTypeParameter(TypeParameterSyntax node) =>
        Normalize(
            (TypeParameterSyntax)base.VisitTypeParameter(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitTypeParameterConstraintClause(TypeParameterConstraintClauseSyntax node) =>
        Normalize(
            (TypeParameterConstraintClauseSyntax)base.VisitTypeParameterConstraintClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitTypeParameterList(TypeParameterListSyntax node) =>
        Normalize(
            (TypeParameterListSyntax)base.VisitTypeParameterList(node)!,
            static current => current.NormalizeInlineSpacing()
        );

#if ROSLYN_5_12_OR_GREATER
    public override SyntaxNode VisitUnionDeclaration(UnionDeclarationSyntax node) =>
        Normalize(
            (UnionDeclarationSyntax)base.VisitUnionDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );
#endif

#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.
    public override SyntaxNode VisitUnsafeExpression(UnsafeExpressionSyntax node) =>
        Normalize(
            (UnsafeExpressionSyntax)base.VisitUnsafeExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );
#pragma warning restore RSEXPERIMENTAL006

    public override SyntaxNode VisitUnsafeStatement(UnsafeStatementSyntax node) =>
        Normalize(
            (UnsafeStatementSyntax)base.VisitUnsafeStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitUsingDirective(UsingDirectiveSyntax node) =>
        Normalize(
            (UsingDirectiveSyntax)base.VisitUsingDirective(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitUsingStatement(UsingStatementSyntax node) =>
        Normalize(
            (UsingStatementSyntax)base.VisitUsingStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitVariableDeclaration(VariableDeclarationSyntax node) =>
        Normalize(
            (VariableDeclarationSyntax)base.VisitVariableDeclaration(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitVariableDeclarator(VariableDeclaratorSyntax node) =>
        Normalize(
            (VariableDeclaratorSyntax)base.VisitVariableDeclarator(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitWhenClause(WhenClauseSyntax node) =>
        Normalize(
            (WhenClauseSyntax)base.VisitWhenClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitWhereClause(WhereClauseSyntax node) =>
        Normalize(
            (WhereClauseSyntax)base.VisitWhereClause(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitWhileStatement(WhileStatementSyntax node) =>
        Normalize(
            (WhileStatementSyntax)base.VisitWhileStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

#if ROSLYN_5_12_OR_GREATER
    public override SyntaxNode VisitWithElement(WithElementSyntax node) =>
        Normalize(
            (WithElementSyntax)base.VisitWithElement(node)!,
            static current => current.NormalizeInlineSpacing()
        );
#endif

    public override SyntaxNode VisitWithExpression(WithExpressionSyntax node) =>
        Normalize(
            (WithExpressionSyntax)base.VisitWithExpression(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    public override SyntaxNode VisitYieldStatement(YieldStatementSyntax node) =>
        Normalize(
            (YieldStatementSyntax)base.VisitYieldStatement(node)!,
            static current => current.NormalizeInlineSpacing()
        );

    private TNode Normalize<TNode>(TNode node, Func<TNode, (TNode Node, bool Changed)> normalize)
        where TNode : SyntaxNode
    {
        (TNode result, bool changed) = normalize(node);

        if (!changed)
        {
            return node;
        }

        ChangesApplied = true;

        if (DoAnalysisOnly)
        {
            ChangedOwners.Add(node);

            return node;
        }

        return result;
    }
}
