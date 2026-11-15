using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InitializerExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(ImplicitObjectCreationExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_empty_value_entry_and_canonical_multiline_bodies() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System.Collections.Generic;

            class Inner
            {
                public int X { get; set; }
            }

            class P
            {
                public int A { get; set; }

                public Inner Inner { get; } = new();
            }

            record R(int A);

            class C
            {
                static R Seed = new(1);

                P objectCompact = new() { A = 1 };
                List<int> collectionCompact = new() { 1, 2 };
                int[] arrayCompact = { 1, 2 };
                Dictionary<int, int> complexCompact = new() { { 1, 2 } };
                R withCompact = Seed with { A = 1 };
                List<int> empty = new() { };
                List<int> spaced = new() {  1 , 2  };

                P separatedEmpty =
                    new()
                    { };

                int[] arrayBelowEquals =
                    { 1, 2 };

                P nestedBelowEquals =
                    new()
                    {
                        Inner =
                            { X = 1 }
                    };

                Dictionary<int, int> chopped =
                    new()
                    {
                        { 1, 2 },
                        { 3, 4 },
                    };

                List<int> multilineEmpty =
                    new()
                    {
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(ImplicitObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_multiline_body_chops_joins_commas_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                List<int> values =
                    new()
                    ↓{
                    1
                        , 2

                    }↑;
            }
            """,
            """
            using System.Collections.Generic;

            class C
            {
                List<int> values =
                    new()
                    {
                        1,
                        2
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(ObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_separated_or_host_moved_compact_body_expands_at_host_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public P() { }

                public P(int a) { }

                public int A { get; set; }
            }

            class C
            {
                object separated =
                    new P
                    ↓{ A = 1 }↑;

                object movedBelow =
                    ↓new P(
                        1
                    ) { A = 2 }↑;
            }
            """,
            """
            class P
            {
                public P() { }

                public P(int a) { }

                public int A { get; set; }
            }

            class C
            {
                object separated =
                    new P
                    {
                        A = 1
                    };

                object movedBelow =
                    new P(
                        1
                    )
                    {
                        A = 2
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(InitializerExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_multiline_complex_element_entry_chops_at_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                Dictionary<int, string> map =
                    new()
                    {
                        ↓{ 1,
                          "one" }↑
                    };
            }
            """,
            """
            using System.Collections.Generic;

            class C
            {
                Dictionary<int, string> map =
                    new()
                    {
                        {
                            1,
                            "one"
                        }
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(ImplicitObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_trailing_comma_is_kept_and_closer_comment_uses_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                List<int> values =
                    new()
                    ↓{
                        1,
                    // last
                    }↑;
            }
            """,
            """
            using System.Collections.Generic;

            class C
            {
                List<int> values =
                    new()
                    {
                        1,
                        // last
                    };
            }
            """
        );
}
