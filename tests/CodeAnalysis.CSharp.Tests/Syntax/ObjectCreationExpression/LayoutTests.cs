using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ObjectCreationExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_attached_spaced_omitted_list_and_canonical_multiline_creations() =>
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
                object spaced = new System.Version  (1, 2);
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
    [TestArea(
        typeof(ObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_whitespace_only_new_type_and_type_opener_breaks_join() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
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
            }
            """,
            """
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
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_protected_type_and_opener_stay_separated_one_level_beyond_preceding_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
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
            }
            """,
            """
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
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine,
        ExplicitUniqueAttribute = "Initializer opener placement"
    )]
    public Task Fix_multiline_initializer_starts_own_line_at_creation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A { get; set; }
            }

            class C
            {
                object trailing =
                    ↓new P {
                        A = 1
                    }↑;

                object separated =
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
                object trailing =
                    new P
                    {
                        A = 1
                    };

                object separated =
                    new P()
                    {
                        A = 1
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Initializer opener placement"
    )]
    public Task Fix_multiline_header_moves_compact_initializer_below_intact() =>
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
                    ) { A = 2 }↑;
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
                    { A = 2 };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        ExplicitUniqueAttribute = "Initializer opener placement"
    )]
    public Task Fix_separated_compact_initializer_keeps_its_break_at_creation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A { get; set; }
            }

            class C
            {
                object authored =
                    ↓new P
                            { A = 1 }↑;

                object guarded =
                    ↓new P // keep
                            { A = 1 }↑;
            }
            """,
            """
            class P
            {
                public int A { get; set; }
            }

            class C
            {
                object authored =
                    new P
                    { A = 1 };

                object guarded =
                    new P // keep
                    { A = 1 };
            }
            """
        );
}
