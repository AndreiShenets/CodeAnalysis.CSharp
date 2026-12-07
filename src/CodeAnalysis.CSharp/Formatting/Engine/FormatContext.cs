using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax.Shared;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

/// <summary>
/// The syntax-level view formatters use: line and width queries over the current layout, multiline predictions,
/// structural baselines, and gap writes. The gap table stays private; formatters never see it.
/// </summary>
internal sealed partial class FormatContext
{
    private readonly GapTable _gaps;

    /// <summary>The configured or inferred line ending used for inserted breaks.</summary>
    private readonly SyntaxTrivia _newLine;

    private readonly SemanticModel _semanticModel;
    private readonly Dictionary<ExpressionSyntax, bool> _staticPaths = [];
    private Dictionary<ExpressionSyntax, ConnectedAccessChain>? _accessChains;
    private Dictionary<BlockSyntax, Dictionary<string, (int EndPosition, TypeSyntax? Type)>>? _blockLocals;
    private HashSet<string>? _usingAliasNames;
    private bool _usingAliasesScanned;

    internal FormatContext(
        GapTable gaps,
        FormattingOptions options,
        SyntaxTrivia newLine,
        SemanticModel semanticModel,
        CancellationToken cancellationToken
    )
    {
        _gaps = gaps;
        Options = options;
        _newLine = newLine;
        _semanticModel = semanticModel;
        CancellationToken = cancellationToken;
    }

    internal FormattingOptions Options { get; }

    internal CancellationToken CancellationToken { get; }

    /// <summary>The root of the tree being formatted.</summary>
    internal SyntaxNode Root => _gaps.Root;

    /// <summary>Returns the cached structural <see cref="ConnectedAccessChain"/> for <paramref name="root"/>.</summary>
    internal ConnectedAccessChain GetAccessChain(ExpressionSyntax root)
    {
        _accessChains ??= [];

        if (!_accessChains.TryGetValue(root, out ConnectedAccessChain? chain))
        {
            chain = new ConnectedAccessChain(root, this);
            _accessChains[root] = chain;
        }

        return chain;
    }

    /// <summary>
    /// Tests whether an expression is a static path prefix: a namespace or type that a member access qualifies,
    /// as in <c>System.Console</c>. Binds lazily and memoizes the result.
    /// </summary>
    internal bool IsStaticPath(ExpressionSyntax expression)
    {
        if (expression.Parent is not MemberAccessExpressionSyntax access
            || access.Expression != expression
            || !access.IsKind(SyntaxKind.SimpleMemberAccessExpression)
            || expression
                is not (
                    SimpleNameSyntax
                    or AliasQualifiedNameSyntax
                    or PredefinedTypeSyntax
                    or MemberAccessExpressionSyntax
                )
        )
        {
            return false;
        }

        if (expression is PredefinedTypeSyntax)
        {
            return true;
        }

        if (!_staticPaths.TryGetValue(expression, out bool result))
        {
            result =
                !IsKnownNonStaticValuePrefix(expression)
                && _semanticModel.GetSymbolInfo(expression, CancellationToken).Symbol
                    is INamespaceSymbol or INamedTypeSymbol;

            _staticPaths[expression] = result;
        }

        return result;
    }

    /// <summary>
    /// Fast syntactic check: returns true when the leftmost identifier of <paramref name="expression"/> is provably
    /// an in-scope local variable or parameter whose explicit type cannot trigger C#'s Color-Color rule (§12.8.7.2).
    /// </summary>
    private bool IsKnownNonStaticValuePrefix(ExpressionSyntax expression)
    {
        ExpressionSyntax leftmost = expression;

        while (leftmost is MemberAccessExpressionSyntax member)
        {
            leftmost = member.Expression;
        }

        if (leftmost is not IdentifierNameSyntax identifier)
        {
            return false;
        }

        string name = identifier.Identifier.ValueText;
        TextSpan span = identifier.Span;

        for (SyntaxNode? current = identifier.Parent; current is not null; current = current.Parent)
        {
            switch (current)
            {
                case BlockSyntax block:
                    Dictionary<string, (int EndPosition, TypeSyntax? Type)> locals = GetBlockLocals(block);

                    if (locals.TryGetValue(name, out (int EndPosition, TypeSyntax? Type) local))
                    {
                        return local.Type is not null
                            && local.EndPosition <= span.Start
                            && IsDefinitelyDifferentType(local.Type, name);
                    }

                    break;

                case ForEachStatementSyntax forEach
                when
                    forEach.Identifier.ValueText == name
                    && forEach.Statement
                        .Span
                        .Contains(span)
                :
                    return IsDefinitelyDifferentType(forEach.Type, name);

                case CatchClauseSyntax catchClause
                when
                    catchClause.Declaration is { Identifier.ValueText: var catchName }
                    && catchName == name
                    && catchClause.Block
                        .Span
                        .Contains(span)
                :
                    return IsDefinitelyDifferentType(catchClause.Declaration.Type, name);

                case UsingStatementSyntax usingStatement
                when
                    usingStatement.Declaration is { } usingDecl
                    && usingStatement.Statement
                        .Span
                        .Contains(span)
                :
                    foreach (VariableDeclaratorSyntax variable in usingDecl.Variables)
                    {
                        if (variable.Identifier.ValueText == name)
                        {
                            return IsDefinitelyDifferentType(usingDecl.Type, name);
                        }
                    }

                    break;

                case ForStatementSyntax forStatement
                when
                    forStatement.Declaration is { } forDecl
                    && !forDecl.Span.Contains(span)
                :
                    foreach (VariableDeclaratorSyntax variable in forDecl.Variables)
                    {
                        if (variable.Identifier.ValueText == name)
                        {
                            return IsDefinitelyDifferentType(forDecl.Type, name);
                        }
                    }

                    break;

                case SimpleLambdaExpressionSyntax simpleLambda
                when
                    simpleLambda.Body
                        .Span
                        .Contains(span)
                :
                    if (simpleLambda.Parameter
                        .Identifier
                        .ValueText
                        == name
                    )
                    {
                        return false;
                    }

                    break;

                case ParenthesizedLambdaExpressionSyntax lambda
                when
                    lambda.Body
                        .Span
                        .Contains(span)
                :
                    if (TryCheckParameters(lambda.ParameterList, name, out bool lambdaResult))
                    {
                        return lambdaResult;
                    }

                    break;

                case AnonymousMethodExpressionSyntax anonymous
                when
                    anonymous.Body
                        .Span
                        .Contains(span)
                :
                    if (TryCheckParameters(anonymous.ParameterList, name, out bool anonymousResult))
                    {
                        return anonymousResult;
                    }

                    break;

                case QueryExpressionSyntax:
                case SwitchExpressionArmSyntax:
                case CasePatternSwitchLabelSyntax:
                    return false;

                case LocalFunctionStatementSyntax localFunc:
                    if ((
                        localFunc.Body
                            ?.Span
                            .Contains(span)
                        == true
                        || localFunc.ExpressionBody
                            ?.Span
                            .Contains(span)
                            == true
                    )
                        && TryCheckParameters(localFunc.ParameterList, name, out bool localFuncResult)
                    )
                    {
                        return localFuncResult;
                    }

                    break;

                case BaseMethodDeclarationSyntax method:
                    return (
                        method.Body
                            ?.Span
                            .Contains(span)
                        == true
                        || method.ExpressionBody
                            ?.Span
                            .Contains(span)
                            == true
                    )
                        && TryCheckParameters(method.ParameterList, name, out bool methodResult)
                        && methodResult;

                case IndexerDeclarationSyntax indexer:
                    return (
                        indexer.AccessorList
                            ?.Span
                            .Contains(span)
                        == true
                        || indexer.ExpressionBody
                            ?.Span
                            .Contains(span)
                            == true
                    )
                        && TryCheckParameters(indexer.ParameterList, name, out bool indexerResult)
                        && indexerResult;

                case TypeDeclarationSyntax:
                    return false;
            }
        }

        return false;
    }

    private Dictionary<string, (int EndPosition, TypeSyntax? Type)> GetBlockLocals(BlockSyntax block)
    {
        _blockLocals ??= [];

        if (_blockLocals.TryGetValue(block, out Dictionary<string, (int EndPosition, TypeSyntax? Type)>? locals))
        {
            return locals;
        }

        locals = [];

        foreach (StatementSyntax statement in block.Statements)
        {
            if (statement is LocalDeclarationStatementSyntax local)
            {
                foreach (VariableDeclaratorSyntax variable in local.Declaration.Variables)
                {
                    string variableName = variable.Identifier.ValueText;

                    locals[variableName] =
                        locals.ContainsKey(variableName)
                            ? (0, null)
                            : (local.Span.End, local.Declaration.Type);
                }
            }

            foreach (
                SingleVariableDesignationSyntax designation
                in statement
                    .DescendantNodes(
                        static node
                            => node
                                is not (
                                    BlockSyntax
                                    or AnonymousFunctionExpressionSyntax
                                    or LocalFunctionStatementSyntax
                                )
                    )
                    .OfType<SingleVariableDesignationSyntax>()
            )
            {
                locals[designation.Identifier.ValueText] = (0, null);
            }
        }

        _blockLocals[block] = locals;

        return locals;
    }

    private bool TryCheckParameters(BaseParameterListSyntax? parameterList, string name, out bool isDefinitelyDifferent)
    {
        if (parameterList is not null)
        {
            foreach (ParameterSyntax parameter in parameterList.Parameters)
            {
                if (parameter.Identifier.ValueText == name)
                {
                    isDefinitelyDifferent =
                        parameter.Type is not null
                        && IsDefinitelyDifferentType(parameter.Type, name);

                    return true;
                }
            }
        }

        isDefinitelyDifferent = false;
        return false;
    }

    private bool IsDefinitelyDifferentType(TypeSyntax type, string variableName)
    {
        while (type is NullableTypeSyntax nullable)
        {
            type = nullable.ElementType;
        }

        if (type.IsVar)
        {
            return false;
        }

        if (type
            is PredefinedTypeSyntax
            or ArrayTypeSyntax
            or TupleTypeSyntax
            or PointerTypeSyntax
            or FunctionPointerTypeSyntax
        )
        {
            return true;
        }

        string? typeSimpleName =
            type switch
            {
                IdentifierNameSyntax id => id.Identifier.ValueText,
                GenericNameSyntax generic => generic.Identifier.ValueText,

                QualifiedNameSyntax qualified =>
                    qualified.Right
                        .Identifier
                        .ValueText,

                AliasQualifiedNameSyntax aliasQualified =>
                    aliasQualified.Name
                        .Identifier
                        .ValueText,

                _ => null
            };

        if (typeSimpleName is null
            || typeSimpleName == variableName
        )
        {
            return false;
        }

        return !IsUsingAlias(typeSimpleName)
            && !IsUsingAlias(variableName);
    }

    private bool IsUsingAlias(string name)
    {
        if (!_usingAliasesScanned)
        {
            _usingAliasesScanned = true;

            foreach (
                SyntaxNode container
                in Root.DescendantNodesAndSelf(
                    static node =>
                        node
                            is CompilationUnitSyntax
                            or BaseNamespaceDeclarationSyntax
                )
            )
            {
                SyntaxList<UsingDirectiveSyntax> usings =
                    container switch
                    {
                        CompilationUnitSyntax unit => unit.Usings,
                        BaseNamespaceDeclarationSyntax ns => ns.Usings,
                        _ => default
                    };

                foreach (UsingDirectiveSyntax directive in usings)
                {
                    if (directive.Alias is { Name.Identifier.ValueText: var alias })
                    {
                        (_usingAliasNames ??= []).Add(alias);
                    }
                }
            }

            foreach (SyntaxTree tree in _semanticModel.Compilation.SyntaxTrees)
            {
                if (tree == Root.SyntaxTree
                    || tree.GetRoot(CancellationToken) is not CompilationUnitSyntax unit
                )
                {
                    continue;
                }

                foreach (UsingDirectiveSyntax directive in unit.Usings)
                {
                    if (directive.GlobalKeyword.RawKind != 0
                        && directive.Alias is { Name.Identifier.ValueText: var alias }
                    )
                    {
                        (_usingAliasNames ??= []).Add(alias);
                    }
                }
            }
        }

        return _usingAliasNames is not null
            && _usingAliasNames.Contains(name);
    }

    /// <summary>Returns a part's first token with text, in O(log N) for nodes.</summary>
    internal SyntaxToken FirstToken(SyntaxNodeOrToken part) =>
        part.IsToken
            ? part.AsToken()
            : _gaps.GetFirstToken(part.AsNode()!);

    /// <summary>Returns a part's last token with text, in O(log N) for nodes.</summary>
    internal SyntaxToken LastToken(SyntaxNodeOrToken part) =>
        part.IsToken
            ? part.AsToken()
            : _gaps.GetLastToken(part.AsNode()!);

    /// <summary>Returns the token before <paramref name="token"/> in the file, or default at its start.</summary>
    internal SyntaxToken PreviousToken(SyntaxToken token)
    {
        int index = _gaps.IndexOf(token) - 1;

        while (index >= 0 && _gaps[index].Span.IsEmpty)
        {
            index--;
        }

        return index >= 0 ? _gaps[index] : default;
    }

    /// <summary>Returns the token after <paramref name="token"/> in the file, skipping zero-width tokens.</summary>
    internal SyntaxToken NextToken(SyntaxToken token)
    {
        int index = _gaps.IndexOf(token) + 1;

        while (index < _gaps.Count && _gaps[index].Span.IsEmpty)
        {
            index++;
        }

        return index < _gaps.Count ? _gaps[index] : default;
    }

    /// <summary>Returns a token's current text, including raw-string indentation overrides.</summary>
    internal string GetText(SyntaxToken token) => _gaps.GetTokenText(_gaps.IndexOf(token));

    /// <summary>Returns a token's current leading trivia.</summary>
    internal SyntaxTriviaList GetLeadingTrivia(SyntaxNodeOrToken part) =>
        _gaps.GetLeading(_gaps.IndexOf(FirstToken(part)));

    /// <summary>Returns a token's current trailing trivia.</summary>
    internal SyntaxTriviaList GetTrailingTrivia(SyntaxNodeOrToken part) =>
        _gaps.GetTrailing(_gaps.IndexOf(LastToken(part)));

    internal bool IsFrozenToken(SyntaxToken token) => _gaps.IsFrozenToken(_gaps.IndexOf(token));
}
