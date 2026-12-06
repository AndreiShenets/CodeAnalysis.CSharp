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
}
