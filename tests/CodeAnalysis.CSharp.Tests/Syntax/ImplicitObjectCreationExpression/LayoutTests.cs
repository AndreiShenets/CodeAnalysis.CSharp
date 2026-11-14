using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ImplicitObjectCreationExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ImplicitObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_attached_spaced_and_canonical_multiline_creations() =>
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
                System.Version compact = new(1, 2);
                System.Version spaced = new (1, 2);
                P initialized = new() { A = 1 };

                P multiline =
                    new(1)
                    {
                        A = 2
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ImplicitObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_whitespace_only_new_opener_break_joins_without_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Version value =
                    ↓new

                        (1, 2)↑;
            }
            """,
            """
            class C
            {
                System.Version value =
                    new(1, 2);
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ImplicitObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_protected_opener_stays_separated_one_level_beyond_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Version value =
                    ↓new // keep
                    (1, 2)↑;
            }
            """,
            """
            class C
            {
                System.Version value =
                    new // keep
                        (1, 2);
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ImplicitObjectCreationExpressionSyntax),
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
                P trailing =
                    ↓new() {
                        A = 1
                    }↑;

                P separated =
                    ↓new()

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
                P trailing =
                    new()
                    {
                        A = 1
                    };

                P separated =
                    new()
                    {
                        A = 1
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ImplicitObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Initializer opener placement"
    )]
    public Task Fix_multiline_argument_list_moves_compact_empty_initializer_below_intact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public P(int a) { }

                public int A { get; set; }
            }

            class C
            {
                P value =
                    ↓new(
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
                P value =
                    new(
                        1
                    )
                    { };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ImplicitObjectCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Empty
    )]
    public Task Fix_predicted_multiline_initializer_starts_own_line_at_creation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                List<int> values =
                    ↓new() { 10000, 20000, 30000, 40000, 50000, 60000, 70000 }↑;
            }
            """,
            """
            using System.Collections.Generic;

            class C
            {
                List<int> values =
                    new()
                    {
                        10000,
                        20000,
                        30000,
                        40000,
                        50000,
                        60000,
                        70000
                    };
            }
            """
        );
}
