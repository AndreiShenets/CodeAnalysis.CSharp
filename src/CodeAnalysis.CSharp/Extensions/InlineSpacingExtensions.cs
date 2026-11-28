using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Extensions;

/// <summary>The separator an owner requires at an inline gap.</summary>
internal enum InlineSeparator
{
    None,
    Space
}

internal static class InlineSpacingExtensions
{
    /// <summary>
    /// Sets the gap between two adjacent tokens to the required separator when both share a line and the gap holds
    /// only whitespace. Otherwise returns both tokens unchanged. The separator moves into the left token's trailing
    /// trivia and the right token's leading trivia becomes empty.
    /// </summary>
    /// <example><code>
    /// // Space:
    /// int     x  →  int x
    /// a+b        →  a + b
    /// // None:
    /// M(   )     →  M()
    /// // Unchanged: the gap crosses a line or holds a comment
    /// a   /*keep*/  +b
    /// </code></example>
    internal static (SyntaxToken Left, SyntaxToken Right) WithInlineSpacing(
        this SyntaxToken left,
        SyntaxToken right,
        InlineSeparator separator
    )
    {
        if (!IsWhitespaceOnly(left.TrailingTrivia) || !IsWhitespaceOnly(right.LeadingTrivia))
        {
            return (left, right);
        }

        // A single one-character whitespace trivia can still be a tab; equivalence compares kind and text in place.
        bool alreadySet =
            right.LeadingTrivia.Count == 0
            && (
                separator == InlineSeparator.Space
                    ? left.TrailingTrivia.Count == 1 && left.TrailingTrivia[0].IsEquivalentTo(SyntaxFactory.Space)
                    : left.TrailingTrivia.Count == 0
            );

        if (alreadySet)
        {
            return (left, right);
        }

        SyntaxTriviaList trailing =
            separator == InlineSeparator.Space
                ? SyntaxFactory.TriviaList(SyntaxFactory.Space)
                : SyntaxFactory.TriviaList();

        return (left.WithTrailingTrivia(trailing), right.WithLeadingTrivia(SyntaxFactory.TriviaList()));
    }

    /// <summary>
    /// Selects the separator that keeps two adjacent tokens lexing as themselves: none when their joined text lexes as
    /// the same token texts as each text alone, otherwise one space so the program's meaning is unchanged. Comparing
    /// texts covers contextual keywords, which the context-free lexer reads as identifiers, and <c>..</c>, which it
    /// reads as two dots.
    /// </summary>
    /// <example><code><![CDATA[
    /// !b, -1, !await x, ..^1  // None
    /// - -x                    // Space: "--x" lexes as "--" "x"
    /// & &x                    // Space: "&&" is one token
    /// .. .5                   // Space: "...5" does not lex as ".." ".5"
    /// ]]></code></example>
    internal static InlineSeparator SeparatorKeepingTokens(this SyntaxToken left, SyntaxToken right) =>
        LexedTexts(left.Text + right.Text).SequenceEqual(LexedTexts(left.Text).Concat(LexedTexts(right.Text)))
            ? InlineSeparator.None
            : InlineSeparator.Space;

    private static IEnumerable<string> LexedTexts(string text) =>
        SyntaxFactory.ParseTokens(text)
            .Where(static token => !token.IsKind(SyntaxKind.EndOfFileToken))
            .Select(static token => token.Text);

    /// <summary>
    /// Applies inline spacing at every gap the node owns: the boundaries between its consecutive direct parts (child
    /// nodes and tokens), where the smallest node containing both neighboring tokens is this node. Zero-width parts are
    /// skipped, so their neighbors form the gap. The owner selects each separator from the two parts;
    /// <see langword="null"/> keeps the authored gap. Child interiors are unchanged.
    /// </summary>
    /// <example>For a parameter list owner returning None inside the parentheses and before commas, Space after
    /// commas:
    /// <code>
    /// // Before:
    /// ( int first ,  int second )
    /// // After (Changed = true):
    /// (int first, int second)
    /// </code></example>
    internal static (TNode Node, bool Changed) WithOwnedInlineSpacing<TNode>(
        this TNode node,
        Func<SyntaxNodeOrToken, SyntaxNodeOrToken, InlineSeparator?> separatorFor
    )
        where TNode : SyntaxNode
    {
        Dictionary<SyntaxToken, SyntaxToken> replacements = [];
        bool changed = false;
        SyntaxNodeOrToken? previous = null;

        foreach (SyntaxNodeOrToken child in node.ChildNodesAndTokens())
        {
            if (child.Span.IsEmpty)
            {
                continue;
            }

            if (previous is { } left && separatorFor(left, child) is { } separator)
            {
                SyntaxToken leftToken = left.LastToken();
                SyntaxToken rightToken = child.FirstToken();

                if (leftToken.IsFrozenGap(rightToken))
                {
                    previous = child;

                    continue;
                }
                SyntaxToken currentLeft =
                    replacements.TryGetValue(leftToken, out SyntaxToken replacedLeft)
                        ? replacedLeft
                        : leftToken;

                SyntaxToken currentRight =
                    replacements.TryGetValue(rightToken, out SyntaxToken replacedRight)
                        ? replacedRight
                        : rightToken;


                (SyntaxToken newLeft, SyntaxToken newRight) =
                    currentLeft.WithInlineSpacing(currentRight, separator);

                if (newLeft != currentLeft || newRight != currentRight)
                {
                    replacements[leftToken] = newLeft;
                    replacements[rightToken] = newRight;
                    changed = true;
                }
            }

            previous = child;
        }

        return changed
            ? (node.ReplaceTokens(replacements.Keys, (original, _) => replacements[original]), true)
            : (node, false);
    }

    /// <summary>
    /// Predicts the separator inline spacing will set between two adjacent tokens, without changing syntax. The
    /// smallest node containing both owns the gap and selects the separator from its direct parts holding each token.
    /// Returns <see langword="null"/> when the owner keeps the authored gap or is not a supported owner.
    /// </summary>
    /// <example>
    /// For <c>int     first</c> in <c>M(int     first)</c>, the parameter owns the gap: Space.
    /// For <c>(</c> and <c>int</c>, the parameter list owns it: None.
    /// </example>
    internal static InlineSeparator? PredictInlineSeparator(this SyntaxToken left, SyntaxToken right)
    {
        // Zero-width tokens, such as the end of file, form no inline gap.
        if (left.Span.IsEmpty || right.Span.IsEmpty)
        {
            return null;
        }

        SyntaxNode? owner = left.Parent;

        while (owner is not null && !owner.Span.Contains(right.Span))
        {
            owner = owner.Parent;
        }

        if (owner is null)
        {
            return null;
        }

        SyntaxNodeOrToken leftPart = owner.ChildThatContainsPosition(left.SpanStart);
        SyntaxNodeOrToken rightPart = owner.ChildThatContainsPosition(right.SpanStart);

        return owner switch
        {
            AccessorDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AccessorListSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AliasQualifiedNameSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AllowsConstraintClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AnonymousMethodExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AnonymousObjectCreationExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AnonymousObjectMemberDeclaratorSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ArgumentListSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ArgumentSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ArrayCreationExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ArrayRankSpecifierSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ArrayTypeSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ArrowExpressionClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AssignmentExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AttributeListSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AwaitExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            PrefixUnaryExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            PostfixUnaryExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            CastExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            RefExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            RangeExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            DeclarationExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            DeclarationPatternSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            VarPatternSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            UnaryPatternSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            RelationalPatternSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            SlicePatternSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ThrowExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            NameColonSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ExpressionColonSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AttributeTargetSpecifierSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AttributeSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AttributeArgumentListSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            AttributeArgumentSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            LabeledStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            BreakStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ContinueStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            GotoStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            InterpolationAlignmentClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            BaseListSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            BinaryExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            BinaryPatternSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            BlockSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            BracketedArgumentListSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            BracketedParameterListSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            CasePatternSwitchLabelSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            CaseSwitchLabelSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            CatchClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            CatchDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            CatchFilterClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            CheckedExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            CheckedStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ClassDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ClassOrStructConstraintSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            CollectionExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            CompilationUnitSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ConditionalAccessExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ConditionalExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ConstructorConstraintSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ConstructorDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ConstructorInitializerSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ConversionOperatorDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            DefaultExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            DefaultSwitchLabelSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            DelegateDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            DestructorDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            DoStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ElementAccessExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ElseClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            EnumDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            EnumMemberDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            EqualsValueClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            EventDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            EventFieldDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ExplicitInterfaceSpecifierSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ExpressionStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ExtensionBlockDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ExternAliasDirectiveSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            FieldDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            FileScopedNamespaceDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            FinallyClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            FixedStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ForEachStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ForEachVariableStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ForStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            FromClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            FunctionPointerCallingConventionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            FunctionPointerParameterListSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            FunctionPointerParameterSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            FunctionPointerTypeSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            FunctionPointerUnmanagedCallingConventionListSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            GenericNameSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            GroupClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            IfStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ImplicitArrayCreationExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ImplicitObjectCreationExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ImplicitStackAllocArrayCreationExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            IndexerDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            InitializerExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            InterfaceDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            InterpolatedStringExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            InterpolationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            InvocationExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            IsPatternExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            JoinClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            JoinIntoClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            LetClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ListPatternSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            LocalDeclarationStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            LocalFunctionStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            LockStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            MakeRefExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            MemberAccessExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            MemberBindingExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            MethodDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            NameEqualsSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            NamespaceDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            NullableTypeSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ObjectCreationExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            OperatorDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            OrderByClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            OrderingSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ParameterListSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ParameterSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ParenthesizedExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ParenthesizedLambdaExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ParenthesizedPatternSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ParenthesizedVariableDesignationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            PointerTypeSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            PositionalPatternClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            PrimaryConstructorBaseTypeSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            PropertyDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            PropertyPatternClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            QualifiedNameSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            QueryBodySyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            QueryContinuationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            QueryExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            RecordDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            RecursivePatternSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            RefStructConstraintSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            RefTypeExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            RefTypeSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            RefValueExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ReturnStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ScopedTypeSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            SelectClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            SimpleLambdaExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            SizeOfExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            SpreadElementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            StackAllocArrayCreationExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            StructDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            SubpatternSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            SwitchExpressionArmSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            SwitchExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            SwitchSectionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            SwitchStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            ThrowStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            TryStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            TupleElementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            TupleExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            TupleTypeSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            TypeArgumentListSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            TypeOfExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            TypeParameterConstraintClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            TypeParameterListSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            TypeParameterSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
#if ROSLYN_5_12_OR_GREATER
            UnionDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
#endif
#pragma warning disable RSEXPERIMENTAL006 // UnsafeExpressionSyntax is a preview Roslyn API.
            UnsafeExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
#pragma warning restore RSEXPERIMENTAL006
            UnsafeStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            UsingDirectiveSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            UsingStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            VariableDeclarationSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            VariableDeclaratorSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            WhenClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            WhereClauseSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            WhileStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
#if ROSLYN_5_12_OR_GREATER
            WithElementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
#endif
            WithExpressionSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            YieldStatementSyntax owned => owned.InlineSeparatorFor(leftPart, rightPart),
            _ => null
        };
    }

    /// <summary>Reports whether a direct part is the given token.</summary>
    /// <example><c>left.Is(node.OpenParenToken)</c> is true for the list's own <c>(</c>.</example>
    internal static bool Is(this SyntaxNodeOrToken part, SyntaxToken token) =>
        part.IsToken && part.AsToken() == token;

    /// <summary>Reports whether a direct part is the given child node; a missing child matches nothing.</summary>
    /// <example><c>right.Is(node.ArgumentList)</c> is true for the creation's own argument list.</example>
    internal static bool Is(this SyntaxNodeOrToken part, SyntaxNode? child) =>
        child is not null && part.IsNode && part.AsNode() == child;

    /// <summary>Reports whether a direct part is one of the given tokens.</summary>
    /// <example><c>left.IsIn(node.Modifiers)</c> is true for <c>public</c> in <c>public static</c>.</example>
    internal static bool IsIn(this SyntaxNodeOrToken part, SyntaxTokenList tokens) =>
        part.IsToken && tokens.Contains(part.AsToken());

    /// <summary>Reports whether a direct part is an element of the given list.</summary>
    /// <example><c>right.IsIn(node.AttributeLists)</c> is true for <c>[B]</c> in <c>[A][B]</c>.</example>
    internal static bool IsIn<TChild>(this SyntaxNodeOrToken part, SyntaxList<TChild> list)
        where TChild : SyntaxNode =>
        part.IsNode && part.AsNode() is TChild child && list.Contains(child);

    /// <summary>Reports whether a direct part is an element of the given separated list.</summary>
    /// <example><c>right.IsIn(node.Parameters)</c> is true for <c>int second</c> in <c>(int first, int second)</c>.
    /// </example>
    internal static bool IsIn<TChild>(this SyntaxNodeOrToken part, SeparatedSyntaxList<TChild> list)
        where TChild : SyntaxNode =>
        part.IsNode && part.AsNode() is TChild child && list.Contains(child);

    /// <summary>Reports whether a direct part is a separator of the given separated list.</summary>
    /// <example><c>left.IsSeparatorOf(node.Parameters)</c> is true for the comma in <c>(int first, int second)</c>.
    /// </example>
    internal static bool IsSeparatorOf<TChild>(this SyntaxNodeOrToken part, SeparatedSyntaxList<TChild> list)
        where TChild : SyntaxNode =>
        part.IsToken && list.GetSeparators().Contains(part.AsToken());

    /// <summary>Returns a direct part's first token: the token itself, or a child node's first token.</summary>
    internal static SyntaxToken FirstToken(this SyntaxNodeOrToken part) =>
        part.IsToken
            ? part.AsToken()
            : part.AsNode()!.GetFirstToken();

    /// <summary>Returns a direct part's last token: the token itself, or a child node's last token.</summary>
    /// <example>For the statement <c>{ }</c>, returns its <c>}</c>.</example>
    internal static SyntaxToken LastToken(this SyntaxNodeOrToken part) =>
        part.IsToken
            ? part.AsToken()
            : part.AsNode()!.GetLastToken();

    private static bool IsWhitespaceOnly(SyntaxTriviaList trivia)
    {
        foreach (SyntaxTrivia item in trivia)
        {
            if (!item.IsKind(SyntaxKind.WhitespaceTrivia))
            {
                return false;
            }
        }

        return true;
    }
}
