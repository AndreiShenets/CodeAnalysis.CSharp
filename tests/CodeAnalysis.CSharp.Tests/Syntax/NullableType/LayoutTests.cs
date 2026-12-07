using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.NullableType;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(NullableTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_attached_guarded_and_multiline_element_nullable_types() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            #nullable enable
            class C
            {
                int? attached;


                string? reference;

                (int, long)? tuple;

                int[]? array;

                int // keep
                    ? guarded;

                System.Collections.Generic.Dictionary<
                    int,
                    long
                >? multilineElement;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(NullableTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_question_breaks_join_without_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            #nullable enable
            class C
            {
                ↓int
                    ?↑ first;

                ↓(int, long)

                ?↑ second;

                ↓System.Collections.Generic.Dictionary<
                    int,
                    long
                >
                    ?↑ third;
            }
            """,
            """
            #nullable enable
            class C
            {
                int? first;

                (int, long)? second;

                System.Collections.Generic.Dictionary<
                    int,
                    long
                >? third;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(NullableTypeSyntax),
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
    public Task Fix_guarded_question_uses_type_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            #nullable enable
            class C
            {
                ↓int // keep
                ?↑ first;

                ↓string // keep

                        ?↑ second;

                ↓System.Collections.Generic.Dictionary<
                    int,
                    long
                > // keep
                            ?↑ third;
            }
            """,
            """
            #nullable enable
            class C
            {
                int // keep
                    ? first;

                string // keep
                    ? second;

                System.Collections.Generic.Dictionary<
                    int,
                    long
                > // keep
                    ? third;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(NullableTypeSyntax),
            typeof(VariableDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_before_question_mark() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓int	 ?↑ value;
            }
            """,
            """
            class C
            {
                int? value;
            }
            """
        );
}
