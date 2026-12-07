using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Formatting.Syntax;
using Microsoft.CodeAnalysis.CSharp;

namespace AndreiShenets.CodeAnalysis.CSharp.Formatting.Engine;

internal static partial class FormatterRegistry
{
    static partial void RegisterTypesPatternsAndQueries(
        List<(ISyntaxFormatter Formatter, SyntaxKind[] Kinds)> registrations
    )
    {
        registrations.Add(
            (
                GenericNameFormatter.Instance,
                [SyntaxKind.GenericName]
            )
        );

        registrations.Add(
            (
                QualifiedNameFormatter.Instance,
                [SyntaxKind.QualifiedName]
            )
        );

        registrations.Add(
            (
                AliasQualifiedNameFormatter.Instance,
                [SyntaxKind.AliasQualifiedName]
            )
        );

        registrations.Add(
            (
                ArrayTypeFormatter.Instance,
                [SyntaxKind.ArrayType]
            )
        );

        registrations.Add(
            (
                ArrayRankSpecifierFormatter.Instance,
                [SyntaxKind.ArrayRankSpecifier]
            )
        );

        registrations.Add(
            (
                PointerTypeFormatter.Instance,
                [SyntaxKind.PointerType]
            )
        );

        registrations.Add(
            (
                NullableTypeFormatter.Instance,
                [SyntaxKind.NullableType]
            )
        );

        registrations.Add(
            (
                TupleTypeFormatter.Instance,
                [SyntaxKind.TupleType]
            )
        );

        registrations.Add(
            (
                TupleElementFormatter.Instance,
                [SyntaxKind.TupleElement]
            )
        );

        registrations.Add(
            (
                FunctionPointerTypeFormatter.Instance,
                [SyntaxKind.FunctionPointerType]
            )
        );

        registrations.Add(
            (
                FunctionPointerCallingConventionFormatter.Instance,
                [SyntaxKind.FunctionPointerCallingConvention]
            )
        );

        registrations.Add(
            (
                FunctionPointerUnmanagedCallingConventionListFormatter.Instance,
                [
                    SyntaxKind.FunctionPointerUnmanagedCallingConventionList
                ]
            )
        );

        registrations.Add(
            (
                FunctionPointerParameterListFormatter.Instance,
                [SyntaxKind.FunctionPointerParameterList]
            )
        );

        registrations.Add(
            (
                FunctionPointerParameterFormatter.Instance,
                [SyntaxKind.FunctionPointerParameter]
            )
        );

        registrations.Add(
            (
                TypeArgumentListFormatter.Instance,
                [SyntaxKind.TypeArgumentList]
            )
        );

        registrations.Add((RefTypeFormatter.Instance, [SyntaxKind.RefType]));

        registrations.Add(
            (
                ScopedTypeFormatter.Instance,
                [SyntaxKind.ScopedType]
            )
        );

        registrations.Add(
            (
                TypeParameterListFormatter.Instance,
                [SyntaxKind.TypeParameterList]
            )
        );

        registrations.Add(
            (
                TypeParameterFormatter.Instance,
                [SyntaxKind.TypeParameter]
            )
        );

        registrations.Add(
            (
                TypeParameterConstraintClauseFormatter.Instance,
                [SyntaxKind.TypeParameterConstraintClause]
            )
        );

        registrations.Add(
            (
                ClassOrStructConstraintFormatter.Instance,
                [
                    SyntaxKind.ClassConstraint,
                    SyntaxKind.StructConstraint
                ]
            )
        );

        registrations.Add(
            (
                ConstructorConstraintFormatter.Instance,
                [SyntaxKind.ConstructorConstraint]
            )
        );

        registrations.Add(
            (
                AllowsConstraintClauseFormatter.Instance,
                [SyntaxKind.AllowsConstraintClause]
            )
        );

        registrations.Add(
            (
                RefStructConstraintFormatter.Instance,
                [SyntaxKind.RefStructConstraint]
            )
        );

        registrations.Add(
            (
                DeclarationPatternFormatter.Instance,
                [SyntaxKind.DeclarationPattern]
            )
        );

        registrations.Add(
            (
                VarPatternFormatter.Instance,
                [SyntaxKind.VarPattern]
            )
        );

        registrations.Add(
            (
                UnaryPatternFormatter.Instance,
                [SyntaxKind.NotPattern]
            )
        );

        registrations.Add(
            (
                RelationalPatternFormatter.Instance,
                [SyntaxKind.RelationalPattern]
            )
        );

        registrations.Add(
            (
                SlicePatternFormatter.Instance,
                [SyntaxKind.SlicePattern]
            )
        );

        registrations.Add(
            (
                BinaryPatternFormatter.Instance,
                [SyntaxKind.AndPattern, SyntaxKind.OrPattern]
            )
        );

        registrations.Add(
            (
                ParenthesizedPatternFormatter.Instance,
                [SyntaxKind.ParenthesizedPattern]
            )
        );

        registrations.Add(
            (
                RecursivePatternFormatter.Instance,
                [SyntaxKind.RecursivePattern]
            )
        );

        registrations.Add(
            (
                PropertyPatternClauseFormatter.Instance,
                [SyntaxKind.PropertyPatternClause]
            )
        );

        registrations.Add(
            (
                PositionalPatternClauseFormatter.Instance,
                [SyntaxKind.PositionalPatternClause]
            )
        );

        registrations.Add(
            (
                SubpatternFormatter.Instance,
                [SyntaxKind.Subpattern]
            )
        );

        registrations.Add(
            (
                ListPatternFormatter.Instance,
                [SyntaxKind.ListPattern]
            )
        );

        registrations.Add(
            (
                QueryExpressionFormatter.Instance,
                [SyntaxKind.QueryExpression]
            )
        );

        registrations.Add(
            (
                QueryBodyFormatter.Instance,
                [SyntaxKind.QueryBody]
            )
        );

        registrations.Add(
            (
                QueryContinuationFormatter.Instance,
                [SyntaxKind.QueryContinuation]
            )
        );

        registrations.Add(
            (
                FromClauseFormatter.Instance,
                [SyntaxKind.FromClause]
            )
        );

        registrations.Add(
            (
                LetClauseFormatter.Instance,
                [SyntaxKind.LetClause]
            )
        );

        registrations.Add(
            (
                JoinClauseFormatter.Instance,
                [SyntaxKind.JoinClause]
            )
        );

        registrations.Add(
            (
                JoinIntoClauseFormatter.Instance,
                [SyntaxKind.JoinIntoClause]
            )
        );

        registrations.Add(
            (
                WhereClauseFormatter.Instance,
                [SyntaxKind.WhereClause]
            )
        );

        registrations.Add(
            (
                OrderByClauseFormatter.Instance,
                [SyntaxKind.OrderByClause]
            )
        );

        registrations.Add(
            (
                OrderingFormatter.Instance,
                [
                    SyntaxKind.AscendingOrdering,
                    SyntaxKind.DescendingOrdering
                ]
            )
        );

        registrations.Add(
            (
                SelectClauseFormatter.Instance,
                [SyntaxKind.SelectClause]
            )
        );

        registrations.Add(
            (
                GroupClauseFormatter.Instance,
                [SyntaxKind.GroupClause]
            )
        );
    }
}
