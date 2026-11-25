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

    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(ImplicitObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_missing_whitespace_at_braces_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;

            record R(int Value, int Other);

            class C
            {
                static R seed = new(1, 2);

                R objectValue = new(0, 0) ↓{Value = 1,Other = 2,}↑;
                List<int> list = new() ↓{1,2}↑;
                int[] array = ↓{1,2}↑;
                Dictionary<int, int> map = new() { ↓{1,2}↑ };
                R copy = seed with ↓{Value = 2}↑;
                List<int> empty = new() ↓{}↑;
            }
            """,
            """
            using System.Collections.Generic;

            record R(int Value, int Other);

            class C
            {
                static R seed = new(1, 2);

                R objectValue = new(0, 0) { Value = 1, Other = 2, };
                List<int> list = new() { 1, 2 };
                int[] array = { 1, 2 };
                Dictionary<int, int> map = new() { { 1, 2 } };
                R copy = seed with { Value = 2 };
                List<int> empty = new() { };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(ImplicitObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_excess_whitespace_at_braces_and_commas() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Collections.Generic;

            record R(int Value, int Other);

            class C
            {
                static R seed = new(1, 2);

                R objectValue = new(0, 0) ↓{  	 Value = 1  ,  Other = 2  ,  }↑;
                List<int> list = new() ↓{  1  ,  2  }↑;
                int[] array = ↓{  1  ,  2  }↑;
                Dictionary<int, int> map = new() { ↓{  1  ,  2  }↑ };
                R copy = seed with ↓{  Value = 2  }↑;
                List<int> empty = new() ↓{  }↑;
            }
            """,
            """
            using System.Collections.Generic;

            record R(int Value, int Other);

            class C
            {
                static R seed = new(1, 2);

                R objectValue = new(0, 0) { Value = 1, Other = 2, };
                List<int> list = new() { 1, 2 };
                int[] array = { 1, 2 };
                Dictionary<int, int> map = new() { { 1, 2 } };
                R copy = seed with { Value = 2 };
                List<int> empty = new() { };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(ObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        ExplicitUniqueAttribute = "Spacing normalization precedes object initializer expansion"
    )]
    public Task Fix_excess_whitespace_in_separated_object_initializer_expands_it_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class P
            {
                public int A;
            }

            class C
            {
                void M()
                {
                    var x ↓= new P
                    {  A = 1  }↑;
                }
            }
            """,
            """
            class P
            {
                public int A;
            }

            class C
            {
                void M()
                {
                    var x =
                        new P
                        {
                            A = 1
                        };
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(InitializerExpressionSyntax),
        typeof(ObjectCreationExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "Spacing normalization precedes collection initializer expansion"
    )]
    public Task Fix_missing_whitespace_in_separated_collection_initializer_expands_it_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                object M()
                {
                    return new System.Collections.Generic.List<int>
                    ↓{1, 2}↑;
                }
            }
            """,
            """
            class C
            {
                object M()
                {
                    return new System.Collections.Generic.List<int>
                    {
                        1,
                        2
                    };
                }
            }
            """
        );
}
