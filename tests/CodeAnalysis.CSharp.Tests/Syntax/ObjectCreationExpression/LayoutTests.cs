using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ObjectCreationExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_attached_omitted_list_and_canonical_multiline_creations() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class P
            {
                public P() { }

                public P(int a) { }

                public int A { get; set; }
            }

            class C
            {
                object compact = new System.Version(1, 2);
                object omitted = new P { A = 1 };
                object empty = new P() { };

                object multilineType =
                    new System.Tuple<
                        int
                    >(1);

                object initialized =
                    new P(1)
                    {
                        A = 2
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_header_breaks_join_and_multiline_initializer_starts_own_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A { get; set; }
            }

            class C
            {
                object type =
                    ↓new

                        System.Version(1, 2)↑;

                object opener =
                    ↓new System.Version

                        (1, 2)↑;

                object multilineType =
                    ↓new System.Tuple<
                        int
                    >
                    (1)↑;

                object trailingInitializer =
                    ↓new P {
                        A = 1
                    }↑;

                object separatedInitializer =
                    ↓new P()

                        {
                        A = 1
                    }↑;
            }
            """,
            """
            class P
            {
                public int A { get; set; }
            }

            class C
            {
                object type =
                    new System.Version(1, 2);

                object opener =
                    new System.Version(1, 2);

                object multilineType =
                    new System.Tuple<
                        int
                    >(1);

                object trailingInitializer =
                    new P
                    {
                        A = 1
                    };

                object separatedInitializer =
                    new P()
                    {
                        A = 1
                    };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_protected_parts_and_separated_initializer_keep_their_breaks_at_creation_relative_levels() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
            }

            class C
            {
                object type =
                    ↓new // keep
                    System.Version(1, 2)↑;

                object opener =
                    ↓new System.Version // keep
                    (1, 2)↑;

                object both =
                    ↓new // keep
                        System.Version // keep
                    (1, 2)↑;

                object authoredInitializer =
                    ↓new P
                            { }↑;

                object guardedInitializer =
                    ↓new P // keep
                            { }↑;
            }
            """,
            """
            class P
            {
            }

            class C
            {
                object type =
                    new // keep
                        System.Version(1, 2);

                object opener =
                    new System.Version // keep
                        (1, 2);

                object both =
                    new // keep
                        System.Version // keep
                            (1, 2);

                object authoredInitializer =
                    new P
                    { };

                object guardedInitializer =
                    new P // keep
                    { };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_header_moves_compact_empty_initializer_below_intact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public P(int a) { }

                public int A { get; set; }
            }

            class C
            {
                object value =
                    ↓new P(
                        1
                    ) { }↑;
            }
            """,
            """
            class P
            {
                public P(int a) { }

                public int A { get; set; }
            }

            class C
            {
                object value =
                    new P(
                        1
                    )
                    { };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_type_arguments_and_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P { }

            class C
            {
                P first = ↓new@P(){ }↑;
                P second = ↓new@P{ }↑;
            }
            """,
            """
            class P { }

            class C
            {
                P first = new @P() { };
                P second = new @P { };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_type_arguments_and_initializer() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P { }

            class C
            {
                P first = ↓new	 @P  ()  { }↑;
                P second = ↓new  @P  { }↑;
            }
            """,
            """
            class P { }

            class C
            {
                P first = new @P() { };
                P second = new @P { };
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ObjectCreationExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_joinable_qualified_type_break_places_guarded_arguments_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object d =
                    new ↓System
                        .Tuple<int>↑ // keep
                        ↓(
                        1)↑;
            }
            """,
            """
            class C
            {
                object d =
                    new System.Tuple<int> // keep
                        (
                            1
                        );
            }
            """
        );
}
