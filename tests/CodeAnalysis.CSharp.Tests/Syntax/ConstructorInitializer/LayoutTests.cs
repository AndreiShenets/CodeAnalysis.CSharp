using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ConstructorInitializer;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ConstructorInitializerSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_joins_base_and_this_keywords_to_argument_lists() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    C()
                        ↓: this
                        (0)↑
                    { }

                    C(int value)
                        ↓: base
                        ()↑
                    { }
                }
                """,
                """
                class C
                {
                    C()
                        : this(0)
                    { }

                    C(int value)
                        : base()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorInitializerSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_inline_initializer_and_both_separated_colon_forms() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C : System.Exception
            {
                C() : base() { }
                C(string text) : this() { }

                C(int value)
                    : this()
                { }

                C(bool value) :
                    base // arguments
                    ()
                { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConstructorInitializerSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_keyword_boundaries_keep_flat_continuations_after_both_colon_forms() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C
                {
                    public
                        C()
                        ↓: /* target
                  exact */

                /* keyword
                  detail */ this(0)↑
                    { }

                    C(int value) ↓:

                base()↑
                    { }
                }
                """,
                """
                class C
                {
                    public
                        C()
                        : /* target
                  exact */
                        /* keyword
                          detail */
                        this(0)
                    { }

                    C(int value) :
                        base()
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorInitializerSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment | TriviaKind.BlockComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_protected_argument_opener_moves_without_changing_preformatted_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C(string text)
                        ↓: base // arguments

                /* opener */ (
                            text
                        )↑
                    { }
                }
                """,
                """
                class C : System.Exception
                {
                    C(string text)
                        : base // arguments
                        /* opener */
                        (
                            text
                        )
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorInitializerSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_multiline_keyword_comment_separates_opener_and_preserves_attached_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C(string text)
                        ↓: base /* keyword
                  exact */ (text)↑
                    { }
                }
                """,
                """
                class C : System.Exception
                {
                    C(string text)
                        : base /* keyword
                  exact */
                        (text)
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorInitializerSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_joins_leading_colons_to_base_and_this_keywords() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class C : System.Exception
                {
                    C()
                        ↓:
                        this(string.Empty)↑
                    { }

                    C(string text)
                        ↓:

                        base
                        (text)↑
                    { }
                }
                """,
                """
                class C : System.Exception
                {
                    C()
                        : this(string.Empty)
                    { }

                    C(string text)
                        : base(text)
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ConstructorInitializerSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_at_colon_and_argument_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C() ↓:this(0)↑ { }

                C(int x) ↓:base()↑ { }
            }
            """,
            """
            class C
            {
                C() : this(0) { }

                C(int x) : base() { }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ConstructorInitializerSyntax),
            typeof(ConstructorDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_at_colon_and_argument_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C() ↓: 	this  (0)↑ { }

                C(int x) ↓:  base  ()↑ { }
            }
            """,
            """
            class C
            {
                C() : this(0) { }

                C(int x) : base() { }
            }
            """
        );
}
