using AndreiShenets.CodeAnalysis.CSharp.Extensions;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;

/// <summary>
/// Signature, value and initializer queries shared across declarations, lambdas and creations.
/// </summary>
internal static class DeclarationLayout
{
    /// <summary>Tests whether a host's signature spans lines: its parameter list or its return type.</summary>
    internal static bool HasMultilineSignature(this FormatContext context, SyntaxNode host)
    {
        (TypeSyntax? returnType, SyntaxNode? list) = GetSignatureParts(host);

        if (list is null)
        {
            return false;
        }

        bool multilineList =
            list is ParameterListSyntax parameterList
                ? !context.IsSingleLineAfterEmptyJoin(parameterList)
                : context.IsMultiline(list);

        return multilineList || context.IsMultilineReturnType(returnType);
    }

    /// <summary>Predicts a header: a header part that stays multiline, and whether the signature stays multiline.</summary>
    internal static HeaderPrediction PredictHeader(this FormatContext context, SyntaxNode host, SyntaxToken firstHeaderToken) =>
        new(
            context.HasPartThatWillBeMultiline(host, firstHeaderToken, host.GetLastToken(), includeWidth: false),
            context.SignatureStaysMultiline(host)
        );

    /// <summary>Tests whether the return type or parameter list stays multiline without width steps.</summary>
    internal static bool SignatureStaysMultiline(this FormatContext context, SyntaxNode host)
    {
        (TypeSyntax? returnType, SyntaxNode? list) = GetSignatureParts(host);

        return (returnType is not null && context.StaysMultiline(returnType, includeWidth: false))
            || (list is not null && context.StaysMultiline(list, includeWidth: false));
    }

    /// <summary>Returns a host's parameter list, or null for a host without one.</summary>
    internal static SyntaxNode? GetSignatureList(SyntaxNode host) => GetSignatureParts(host).List;

    /// <summary>Tests whether a return type, looking through <c>ref</c>, spans lines.</summary>
    internal static bool IsMultilineReturnType(this FormatContext context, TypeSyntax? returnType) =>
        (returnType is RefTypeSyntax refType ? refType.Type : returnType) is { } type
        && context.IsMultiline(type);

    /// <summary>Tests whether a return type, looking through <c>ref</c>, stays multiline without width steps.</summary>
    internal static bool ReturnTypeStaysMultiline(this FormatContext context, TypeSyntax? returnType) =>
        (returnType is RefTypeSyntax refType ? refType.Type : returnType) is { } type
        && context.StaysMultiline(type, includeWidth: false);

    /// <summary>
    /// Tests whether an initializer on <paramref name="tokenOnLine"/>'s line can split after <c>=</c> and the
    /// line up to <c>=</c>, within <paramref name="bound"/> or the full line, then fits.
    /// </summary>
    internal static bool FitsAfterValueSplit(
        this FormatContext context,
        EqualsValueClauseSyntax clause,
        SyntaxNode bound,
        SyntaxToken tokenOnLine
    ) =>
        CanSplitAfterEquals(context, clause, tokenOnLine)
        && !context.IsMaxLineLengthExceeded(
            tokenOnLine,
            bound,
            clause.EqualsToken,
            includeRetainedBoundaryTrivia: true
        );

    /// <summary>As <see cref="FitsAfterValueSplit(FormatContext, EqualsValueClauseSyntax, SyntaxNode, SyntaxToken)"/>,
    /// with the line starting at <paramref name="indentCount"/> levels.</summary>
    internal static bool FitsAfterValueSplit(
        this FormatContext context,
        EqualsValueClauseSyntax clause,
        SyntaxNode bound,
        SyntaxToken tokenOnLine,
        uint indentCount
    ) =>
        CanSplitAfterEquals(context, clause, tokenOnLine)
        && !context.IsMaxLineLengthExceeded(
            tokenOnLine,
            bound,
            indentCount,
            clause.EqualsToken,
            includeRetainedBoundaryTrivia: true
        );

    /// <summary>Tests whether the joined prefix through <c>=</c> fits once the value splits after it.</summary>
    internal static bool FitsAfterJoinedValueSplit(
        this FormatContext context,
        EqualsValueClauseSyntax clause,
        SyntaxToken lineStart
    )
    {
        SyntaxToken equalsToken = clause.EqualsToken;

        return context.OnSameLine(context.PreviousToken(equalsToken), equalsToken)
            && context.OnSameLine(equalsToken, clause.Value.GetFirstToken())
            && !context.IsJoinedPrefixMaxLineLengthExceeded(lineStart, equalsToken);
    }

    /// <summary>
    /// Tests whether a type's line fits once a following reduction point applies: an expression body's arrow, a
    /// parameter list that chops, or an initializer that splits after <c>=</c>.
    /// </summary>
    internal static bool FitsAfterFollowingReduction(
        this FormatContext context,
        SyntaxNode type,
        SyntaxToken tokenOnLine,
        bool joined = false
    )
    {
        SyntaxNode root = context.Gaps.Root;

        if (GetFollowingExpressionBody(type) is { } expressionBody
            && SharesLine(expressionBody.ArrowToken)
            && !Exceeds(expressionBody.ArrowToken)
        )
        {
            return true;
        }

        if (GetFollowingParameterList(type) is { Parameters.Count: > 0 } parameters
            && SharesLine(parameters.GetFirstToken())
        )
        {
            return !Exceeds(parameters.GetFirstToken());
        }

        return GetFollowingInitializer(type) is { } initializer
            && (
                joined
                    ? SharesLine(initializer.EqualsToken) && context.FitsAfterJoinedValueSplit(initializer, tokenOnLine)
                    : context.FitsAfterValueSplit(initializer, root, tokenOnLine)
            );

        // Joined, the type's last line holds the reduction point once the type's breaks join.
        bool SharesLine(SyntaxToken token) =>
            context.OnSameLine(
                joined
                    ? type.GetLastToken()
                    : tokenOnLine,
                token
            );

        bool Exceeds(SyntaxToken last) =>
            joined
                ? context.IsJoinedPrefixMaxLineLengthExceeded(tokenOnLine, last)
                : context.IsMaxLineLengthExceeded(tokenOnLine, root, last);
    }

    /// <summary>Returns the initializer after a declaration's type, looking through type wrappers.</summary>
    internal static EqualsValueClauseSyntax? GetFollowingInitializer(SyntaxNode type)
    {
        SyntaxNode outermost = GetOutermostTypeWrapper(type);

        return outermost.Parent is VariableDeclarationSyntax declaration && declaration.Type == outermost
            ? declaration.Variables.FirstOrDefault()?.Initializer
            : null;
    }

    /// <summary>Returns the parameter list after a signature's return type, looking through type wrappers.</summary>
    internal static BaseParameterListSyntax? GetFollowingParameterList(SyntaxNode type)
    {
        SyntaxNode outermost = GetOutermostTypeWrapper(type);

        return outermost.Parent switch
        {
            MethodDeclarationSyntax method when method.ReturnType == outermost => method.ParameterList,
            LocalFunctionStatementSyntax function when function.ReturnType == outermost => function.ParameterList,
            DelegateDeclarationSyntax declaration when declaration.ReturnType == outermost => declaration.ParameterList,
            OperatorDeclarationSyntax declaration when declaration.ReturnType == outermost => declaration.ParameterList,
            ConversionOperatorDeclarationSyntax declaration when declaration.Type == outermost
                => declaration.ParameterList,
            IndexerDeclarationSyntax indexer when indexer.Type == outermost => indexer.ParameterList,
            ParenthesizedLambdaExpressionSyntax lambda when lambda.ReturnType == outermost => lambda.ParameterList,
            _ => null
        };
    }

    /// <summary>Returns the expression body after a signature's return type, looking through type wrappers.</summary>
    internal static ArrowExpressionClauseSyntax? GetFollowingExpressionBody(SyntaxNode type)
    {
        SyntaxNode outermost = GetOutermostTypeWrapper(type);

        return outermost.Parent switch
        {
            MethodDeclarationSyntax method when method.ReturnType == outermost => method.ExpressionBody,
            LocalFunctionStatementSyntax function when function.ReturnType == outermost => function.ExpressionBody,
            OperatorDeclarationSyntax declaration when declaration.ReturnType == outermost => declaration.ExpressionBody,
            ConversionOperatorDeclarationSyntax declaration when declaration.Type == outermost
                => declaration.ExpressionBody,
            IndexerDeclarationSyntax indexer when indexer.Type == outermost => indexer.ExpressionBody,
            _ => null
        };
    }

    /// <summary>
    /// Places an initializer below its creation header when it will be multiline or the header already puts it
    /// there.
    /// </summary>
    internal static bool ReformatInitializerPlacement(
        this FormatContext context,
        ExpressionSyntax node,
        InitializerExpressionSyntax? initializer,
        uint indentCount,
        bool willBeMultiline
    )
    {
        if (initializer is null || (!willBeMultiline && !context.PlacesInitializerBelowHeader(node, initializer)))
        {
            return false;
        }

        return context.ReformatBoundary(
            context.PreviousToken(initializer.OpenBraceToken),
            initializer,
            BoundaryLayout.Structural(indentCount, breakRequired: true)
        );
    }

    /// <summary>Tests whether an initializer starts below its header, or the header itself spans lines.</summary>
    internal static bool PlacesInitializerBelowHeader(
        this FormatContext context,
        ExpressionSyntax node,
        InitializerExpressionSyntax initializer
    )
    {
        SyntaxToken previous = context.PreviousToken(initializer.OpenBraceToken);

        return !context.OnSameLine(previous, initializer.OpenBraceToken)
            || context.HasBreakBetweenDirectParts(node, node.GetFirstToken(), previous);
    }

    /// <summary>Tests whether a creation header before its initializer has a part that will be multiline.</summary>
    internal static bool HasHeaderPartThatWillBeMultiline(
        this FormatContext context,
        ExpressionSyntax node,
        InitializerExpressionSyntax? initializer,
        bool includeWidth = true
    ) =>
        initializer is not null
        && context.HasPartThatWillBeMultiline(
            node,
            node.GetFirstToken(),
            context.PreviousToken(initializer.OpenBraceToken),
            includeWidth
        );

    /// <summary>
    /// Tests whether a query clause operand is multiline: without width steps, or with them when the keyword line
    /// fits.
    /// </summary>
    internal static bool IsOperandMultiline(
        this FormatContext context,
        SyntaxToken keyword,
        ExpressionSyntax operand
    ) =>
        context.WillBeMultiline(operand, includeWidth: false)
        || (
            !IsKeywordLineExceeded(context, keyword, operand)
            && context.WillBeMultiline(operand)
        );

    /// <summary>
    /// Places a query clause operand after its keyword, on its own line one level in when it will be multiline or
    /// the keyword line exceeds the maximum.
    /// </summary>
    internal static bool PlaceKeywordOperand(
        this FormatContext context,
        SyntaxNode clause,
        SyntaxToken keyword,
        ExpressionSyntax operand
    )
    {
        bool breakRequired =
            context.WillBeMultiline(operand)
            || IsKeywordLineExceeded(context, keyword, operand);

        return context.ReformatBoundary(
            keyword,
            operand,
            BoundaryLayout.Structural(context.GetBaseline(clause) + 1, breakRequired)
        );
    }

    private static bool IsKeywordLineExceeded(
        FormatContext context,
        SyntaxToken keyword,
        ExpressionSyntax operand
    ) =>
        context.WillJoinToOneLine(operand)
            ? context.IsJoinedMaxLineLengthExceeded(keyword, operand.GetLastToken())
            : context.IsMaxLineLengthExceeded(keyword);

    private static bool CanSplitAfterEquals(FormatContext context, EqualsValueClauseSyntax clause, SyntaxToken tokenOnLine)
    {
        SyntaxToken equalsToken = clause.EqualsToken;

        return context.OnSameLine(context.PreviousToken(equalsToken), equalsToken)
            && context.OnSameLine(equalsToken, clause.Value.GetFirstToken())
            && context.OnSameLine(tokenOnLine, equalsToken);
    }

    private static (TypeSyntax? ReturnType, SyntaxNode? List) GetSignatureParts(SyntaxNode host) =>
        host switch
        {
            MethodDeclarationSyntax method => (method.ReturnType, method.ParameterList),
            LocalFunctionStatementSyntax function => (function.ReturnType, function.ParameterList),
            ConstructorDeclarationSyntax constructor => (null, constructor.ParameterList),
            OperatorDeclarationSyntax @operator => (@operator.ReturnType, @operator.ParameterList),
            ConversionOperatorDeclarationSyntax conversion => (conversion.Type, conversion.ParameterList),
            IndexerDeclarationSyntax indexer => (indexer.Type, indexer.ParameterList),
            ParenthesizedLambdaExpressionSyntax lambda => (lambda.ReturnType, lambda.ParameterList),
            _ => (null, null)
        };

    private static SyntaxNode GetOutermostTypeWrapper(SyntaxNode type)
    {
        SyntaxNode current = type;

        while (current.Parent is { } parent
            && parent switch
            {
                QualifiedNameSyntax => true,
                AliasQualifiedNameSyntax aliased => aliased.Name == current,
                GenericNameSyntax generic => generic.TypeArgumentList == current,
                TypeArgumentListSyntax => true,
                TupleElementSyntax element => element.Type == current,
                TupleTypeSyntax => true,
                FunctionPointerParameterSyntax parameter => parameter.Type == current,
                FunctionPointerParameterListSyntax => true,
                FunctionPointerTypeSyntax functionPointer => functionPointer.ParameterList == current,
                NullableTypeSyntax nullable => nullable.ElementType == current,
                ArrayTypeSyntax array => array.ElementType == current,
                PointerTypeSyntax pointer => pointer.ElementType == current,
                ScopedTypeSyntax scoped => scoped.Type == current,
                RefTypeSyntax refType => refType.Type == current,
                _ => false
            }
        )
        {
            current = parent;
        }

        return current;
    }
}

/// <summary>A header prediction: a header part stays multiline; the signature stays multiline.</summary>
internal readonly record struct HeaderPrediction(bool HeaderPartStaysMultiline, bool SignatureStaysMultiline);
