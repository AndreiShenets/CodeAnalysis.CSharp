using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.GenericName;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_an_attached_opener() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                System.Tuple<int> attached;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_opener_boundary_joins_without_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.↓Tuple

                    <int>↑ value;
            }
            """,
            """
            class C
            {
                System.Tuple<int> value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_protected_detached_opener_uses_name_level_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.↓Tuple // type

            <int>↑ value;
            }
            """,
            """
            class C
            {
                System.Tuple // type
                    <int> value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_opener_on_multiline_comment_final_line_separates_at_name_level_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.↓Tuple /* type
                   exact interior */ <int>↑ value;
            }
            """,
            """
            class C
            {
                System.Tuple /* type
                   exact interior */
                    <int> value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_protected_opener_continues_an_already_continued_return_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓public
                    System.Tuple // result type
            <int> M()
                {
                    return null;
                }↑
            }
            """,
            """
            class C
            {
                public
                    System.Tuple // result type
                        <int>
                    M()
                {
                    return null;
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(TypeArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_protected_opener_of_nested_entry_continues_the_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.Dictionary<
                    int,
                    System.Collections.Generic.↓List // inner
            <string>↑
                > value;
            }
            """,
            """
            class C
            {
                System.Collections.Generic.Dictionary<
                    int,
                    System.Collections.Generic.List // inner
                        <string>
                > value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(InvocationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_generic_method_name_opener_joins_inside_member_access_callee() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M()
                {
                    System.Linq.Enumerable.↓Empty
                        <int>↑();
                }
            }
            """,
            """
            class C
            {
                void M()
                {
                    System.Linq.Enumerable.Empty<int>();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(QualifiedNameSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_type_argument_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.↓Tuple  	 <int>↑ value;
            }
            """,
            """
            class C
            {
                System.Tuple<int> value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(GenericNameSyntax),
            typeof(QualifiedNameSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_type_argument_list_after_qualified_name_uses_continuation_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System // c
                    .↓Tuple // type
                    <int>↑ value;
            }
            """,
            """
            class C
            {
                System // c
                    .Tuple // type
                        <int> value;
            }
            """
        );
}
