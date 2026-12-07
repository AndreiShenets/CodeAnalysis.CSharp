using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

internal static partial class FormatterRegistry
{
    static partial void RegisterStatements(List<(ISyntaxFormatter Formatter, SyntaxKind[] Kinds)> registrations)
    {
        registrations.Add((BlockFormatter.Instance, [SyntaxKind.Block]));

        registrations.Add(
            (
                ExpressionStatementFormatter.Instance,
                [SyntaxKind.ExpressionStatement]
            )
        );

        registrations.Add(
            (
                ReturnStatementFormatter.Instance,
                [SyntaxKind.ReturnStatement]
            )
        );

        registrations.Add(
            (
                ThrowStatementFormatter.Instance,
                [SyntaxKind.ThrowStatement]
            )
        );

        registrations.Add(
            (
                YieldStatementFormatter.Instance,
                [
                    SyntaxKind.YieldReturnStatement,
                    SyntaxKind.YieldBreakStatement
                ]
            )
        );

        registrations.Add(
            (
                BreakStatementFormatter.Instance,
                [SyntaxKind.BreakStatement]
            )
        );

        registrations.Add(
            (
                ContinueStatementFormatter.Instance,
                [SyntaxKind.ContinueStatement]
            )
        );

        registrations.Add(
            (
                GotoStatementFormatter.Instance,
                [
                    SyntaxKind.GotoStatement,
                    SyntaxKind.GotoCaseStatement,
                    SyntaxKind.GotoDefaultStatement
                ]
            )
        );

        registrations.Add(
            (
                LabeledStatementFormatter.Instance,
                [SyntaxKind.LabeledStatement]
            )
        );

        registrations.Add(
            (
                IfStatementFormatter.Instance,
                [SyntaxKind.IfStatement]
            )
        );

        registrations.Add(
            (
                ElseClauseFormatter.Instance,
                [SyntaxKind.ElseClause]
            )
        );

        registrations.Add(
            (
                WhileStatementFormatter.Instance,
                [SyntaxKind.WhileStatement]
            )
        );

        registrations.Add(
            (
                DoStatementFormatter.Instance,
                [SyntaxKind.DoStatement]
            )
        );

        registrations.Add(
            (
                ForStatementFormatter.Instance,
                [SyntaxKind.ForStatement]
            )
        );

        registrations.Add(
            (
                ForEachStatementFormatter.Instance,
                [SyntaxKind.ForEachStatement]
            )
        );

        registrations.Add(
            (
                ForEachVariableStatementFormatter.Instance,
                [SyntaxKind.ForEachVariableStatement]
            )
        );

        registrations.Add(
            (
                SwitchStatementFormatter.Instance,
                [SyntaxKind.SwitchStatement]
            )
        );

        registrations.Add(
            (
                SwitchSectionFormatter.Instance,
                [SyntaxKind.SwitchSection]
            )
        );

        registrations.Add(
            (
                CaseSwitchLabelFormatter.Instance,
                [SyntaxKind.CaseSwitchLabel]
            )
        );

        registrations.Add(
            (
                CasePatternSwitchLabelFormatter.Instance,
                [SyntaxKind.CasePatternSwitchLabel]
            )
        );

        registrations.Add(
            (
                DefaultSwitchLabelFormatter.Instance,
                [SyntaxKind.DefaultSwitchLabel]
            )
        );

        registrations.Add(
            (
                WhenClauseFormatter.Instance,
                [SyntaxKind.WhenClause]
            )
        );

        registrations.Add(
            (
                TryStatementFormatter.Instance,
                [SyntaxKind.TryStatement]
            )
        );

        registrations.Add(
            (
                CatchClauseFormatter.Instance,
                [SyntaxKind.CatchClause]
            )
        );

        registrations.Add(
            (
                CatchDeclarationFormatter.Instance,
                [SyntaxKind.CatchDeclaration]
            )
        );

        registrations.Add(
            (
                CatchFilterClauseFormatter.Instance,
                [SyntaxKind.CatchFilterClause]
            )
        );

        registrations.Add(
            (
                FinallyClauseFormatter.Instance,
                [SyntaxKind.FinallyClause]
            )
        );

        registrations.Add(
            (
                LockStatementFormatter.Instance,
                [SyntaxKind.LockStatement]
            )
        );

        registrations.Add(
            (
                UsingStatementFormatter.Instance,
                [SyntaxKind.UsingStatement]
            )
        );

        registrations.Add(
            (
                FixedStatementFormatter.Instance,
                [SyntaxKind.FixedStatement]
            )
        );

        registrations.Add(
            (
                UnsafeStatementFormatter.Instance,
                [SyntaxKind.UnsafeStatement]
            )
        );

        registrations.Add(
            (
                CheckedStatementFormatter.Instance,
                [
                    SyntaxKind.CheckedStatement,
                    SyntaxKind.UncheckedStatement
                ]
            )
        );

        registrations.Add(
            (
                LocalDeclarationStatementFormatter.Instance,
                [SyntaxKind.LocalDeclarationStatement]
            )
        );

        registrations.Add(
            (
                LocalFunctionStatementFormatter.Instance,
                [SyntaxKind.LocalFunctionStatement]
            )
        );
    }
}
