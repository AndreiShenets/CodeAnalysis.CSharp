using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.NullableType;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(NullableTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_question_continues_an_already_continued_return_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓public
                    int // result type
            ? M()
                {
                    return null;
                }↑
            }
            """,
            """
            class C
            {
                public
                    int // result type
                        ?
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
            typeof(NullableTypeSyntax),
            typeof(TupleElementSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_tuple_element_question_joins_and_keeps_the_tuple_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                (↓int
                    ?↑ first, long second) value;
            }
            """,
            """
            class C
            {
                (int? first, long second) value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(NullableTypeSyntax),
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
    public Task Fix_type_argument_questions_join_or_continue_the_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.Dictionary<
                    ↓int
                        ?↑,
                    ↓long // keep
            ?↑
                > value;
            }
            """,
            """
            class C
            {
                System.Collections.Generic.Dictionary<
                    int?,
                    long // keep
                        ?
                > value;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(NullableTypeSyntax),
            typeof(DefaultExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_question_joins_through_otherwise_unformatted_default() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int? value =
                    default(↓int
                        ?↑);
            }
            """,
            """
            class C
            {
                int? value =
                    default(int?);
            }
            """
        );
}
