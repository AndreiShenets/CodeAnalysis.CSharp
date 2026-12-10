using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WithExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_compact_separated_empty_and_canonical_multiline_initializers() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            record R(int A, int B);

            class C
            {
                static R Seed = new(1, 2);

                static R Create(int a) => new(a, a);

                R compact = Seed with { A = 1 };

                R separatedEmpty =
                    Seed with
                    { };

                R multiline =
                    Seed with
                    {
                        A = 1,
                        B = 2
                    };

                R multilineReceiver =
                    Create(
                        1
                    )
                        with
                    { };

                R separatedWith =
                    Seed
                        with
                    {
                        A = 1
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_multiline_initializer_starts_own_line_at_with_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record R(int A);

            class C
            {
                static R Seed = new(1);

                R trailing =
                    ↓Seed with {
                        A = 1
                    }↑;

                R separated =
                    ↓Seed with

                        {
                        A = 1
                    }↑;
            }
            """,
            """
            record R(int A);

            class C
            {
                static R Seed = new(1);

                R trailing =
                    Seed with
                    {
                        A = 1
                    };

                R separated =
                    Seed with
                    {
                        A = 1
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_predicted_multiline_initializer_starts_own_line_at_with_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record R(int Alpha, int Bravo, int Charlie, int Delta);

            class C
            {
                static R Seed = new(1, 2, 3, 4);

                R value =
                    ↓Seed with { Alpha = 1, Bravo = 2, Charlie = 3, Delta = 4 }↑;
            }
            """,
            """
            record R(int Alpha, int Bravo, int Charlie, int Delta);

            class C
            {
                static R Seed = new(1, 2, 3, 4);

                R value =
                    Seed with
                    {
                        Alpha = 1,
                        Bravo = 2,
                        Charlie = 3,
                        Delta = 4
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_multiline_receiver_moves_with_and_initializer_to_own_lines_one_level_in() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record R(int A);

            class C
            {
                static R Create(int a) => new(a);

                R empty =
                    ↓Create(
                        1
                    ) with { }↑;

                R compact =
                    ↓Create(
                        1
                    ) with { A = 1 }↑;

                R multiline =
                    ↓Create(
                        1
                    ) with {
                        A = 1
                    }↑;
            }
            """,
            """
            record R(int A);

            class C
            {
                static R Create(int a) => new(a);

                R empty =
                    Create(
                        1
                    )
                        with
                    { };

                R compact =
                    Create(
                        1
                    )
                        with
                    {
                        A = 1
                    };

                R multiline =
                    Create(
                        1
                    )
                        with
                    {
                        A = 1
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        DotnetFormatCompatibility = false
    )]
    public Task Fix_multiline_receiver_indents_initializer_under_with_when_dotnet_format_compatibility_is_disabled() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithDotnetFormatCompatibility(false)
            .VerifyAsync(
                """
                record R(int A);

                class C
                {
                    static R Create(int a) => new(a);

                    R empty =
                        ↓Create(
                            1
                        ) with { }↑;

                    R compact =
                        ↓Create(
                            1
                        ) with { A = 1 }↑;

                    R multiline =
                        ↓Create(
                            1
                        ) with {
                            A = 1
                        }↑;
                }
                """,
                """
                record R(int A);

                class C
                {
                    static R Create(int a) => new(a);

                    R empty =
                        Create(
                            1
                        )
                            with
                            { };

                    R compact =
                        Create(
                            1
                        )
                            with
                            {
                                A = 1
                            };

                    R multiline =
                        Create(
                            1
                        )
                            with
                            {
                                A = 1
                            };
                }
                """
            );

    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine,
        Trivia = TriviaKind.LineComment
    )]
    public Task Fix_separated_with_continues_one_level_in() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record R(int A);

            class C
            {
                static R Seed = new(1);

                R value =
                    ↓Seed
                            with { A = 1 }↑;

                R gap =
                    ↓Seed

                    with { }↑;

                R guarded =
                    ↓Seed // keep
                    with { }↑;

                R nested =
                    ↓Seed
                        with { A = 1 }
                        with { A = 2 }↑;
            }
            """,
            """
            record R(int A);

            class C
            {
                static R Seed = new(1);

                R value =
                    Seed
                        with
                    {
                        A = 1
                    };

                R gap =
                    Seed
                        with
                    { };

                R guarded =
                    Seed // keep
                        with
                    { };

                R nested =
                    Seed
                        with
                    {
                        A = 1
                    }
                        with
                    {
                        A = 2
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single
    )]
    public Task Fix_predicted_multiline_receiver_moves_with_and_initializer_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            record R(int A);

            class C
            {
                static R[] Seeds = [];

                static bool IsActive(R r) => true;

                static R Copy(R r) => r;

                R value =
                    ↓Seeds.Where(IsActive).Select(Copy).First() with { A = 1 }↑;
            }
            """,
            """
            using System.Linq;

            record R(int A);

            class C
            {
                static R[] Seeds = [];

                static bool IsActive(R r) => true;

                static R Copy(R r) => r;

                R value =
                    Seeds.Where(IsActive)
                        .Select(Copy)
                        .First()
                        with
                    {
                        A = 1
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_missing_whitespace_around_with_keyword() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record R(int A);

            class C
            {
                static R Create() => new(1);

                R copy = ↓Create()with{ A = 2 }↑;
            }
            """,
            """
            record R(int A);

            class C
            {
                static R Create() => new(1);

                R copy = Create() with { A = 2 };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_excess_whitespace_around_with_keyword() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record R(int A);

            class C
            {
                static R Create() => new(1);

                R copy = ↓Create()	 with  { A = 2 }↑;
            }
            """,
            """
            record R(int A);

            class C
            {
                static R Create() => new(1);

                R copy = Create() with { A = 2 };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "Joinable break inside an initializer assignment"
    )]
    public Task Fix_joinable_assignment_break_keeps_with_host_single_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            record R(int X);

            class C
            {
                int F(int value) => value;

                void M(R d)
                {
                    var v = d with { X = F(↓value
                        :↑ 1) };
                }
            }
            """,
            """
            record R(int X);

            class C
            {
                int F(int value) => value;

                void M(R d)
                {
                    var v = d with { X = F(value: 1) };
                }
            }
            """
        );

    [Test]
    [TestArea(
        typeof(WithExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.JoinableBreak,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_joinable_receiver_break_keeps_compact_initializer_on_the_value_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                record R(int A);

                class C
                {
                    static R Create() => new(1);

                    R copy = ↓Create
                        ()↑ with { A = 2 };
                }
                """,
                """
                record R(int A);

                class C
                {
                    static R Create() => new(1);

                    R copy = Create() with { A = 2 };
                }
                """
            );
}
