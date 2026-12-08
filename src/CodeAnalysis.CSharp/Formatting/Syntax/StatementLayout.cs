using AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;

/// <summary>Statement placement rules shared by statement hosts.</summary>
internal static class StatementLayout
{
    /// <summary>
    /// Selects where a host places a statement's start at statement level <paramref name="statementIndent"/>: a
    /// labeled statement starts with its label one level left.
    /// </summary>
    /// <example>At level 2: <c>retry:</c> / <c>n++;</c> starts at 1; <c>n++;</c> starts at 2.</example>
    internal static uint GetStartIndent(StatementSyntax statement, uint statementIndent) =>
        statement is LabeledStatementSyntax
            ? ToLabelIndent(statementIndent)
            : statementIndent;

    /// <summary>Returns the label level for a statement level: one level left, never below zero.</summary>
    internal static uint ToLabelIndent(uint statementIndent) =>
        statementIndent == 0
            ? 0
            : statementIndent - 1;

    /// <summary>
    /// Reports whether two adjacent statement entries (direct statements or <see cref="GlobalStatementSyntax"/>
    /// wrappers) require a blank line between them: either stays multiline, <paramref name="following"/> is a
    /// <c>return</c> statement, or either is a <c>using</c> / <c>await using</c> local declaration unless both are
    /// single-line <c>using</c> local declarations.
    /// </summary>
    /// <example>
    /// <c>Init();</c> followed by <c>return;</c> or <c>using var a = Open();</c> returns <see langword="true"/>;
    /// <c>using var a = OpenA();</c> followed by <c>await using var b = OpenB();</c> returns <see langword="false"/>.
    /// </example>
    internal static bool RequiresGap(
        FormatContext context,
        SyntaxNode previous,
        SyntaxNode following
    ) =>
        context.StaysMultiline(previous)
        || context.StaysMultiline(following)
        || IsReturnStatement(following)
        || (IsUsingLocalDeclaration(previous) != IsUsingLocalDeclaration(following));

    /// <summary>
    /// Reports whether <paramref name="node"/> (directly or as a <see cref="GlobalStatementSyntax"/> wrapper) is a
    /// <c>return</c> statement.
    /// </summary>
    internal static bool IsReturnStatement(SyntaxNode node) =>
        (
            node is GlobalStatementSyntax global
                ? global.Statement
                : node
        )
        is ReturnStatementSyntax;

    /// <summary>
    /// Reports whether <paramref name="node"/> (directly or as a <see cref="GlobalStatementSyntax"/> wrapper) is a
    /// <c>using</c> or <c>await using</c> local declaration.
    /// </summary>
    internal static bool IsUsingLocalDeclaration(SyntaxNode node) =>
        (
            node is GlobalStatementSyntax global
                ? global.Statement
                : node
        )
            is LocalDeclarationStatementSyntax {
                UsingKeyword.RawKind: not 0
            };
}
