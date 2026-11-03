using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PrimaryConstructorBaseType;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(PrimaryConstructorBaseTypeSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.MultipleBlankLines,
        Items = ItemCount.Single
    )]
    public Task Fix_whitespace_only_attachment_joins_preserving_child_spacing_and_exterior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class B(int value) { }

                class C(int value)
                    : ↓B


                        (  value  )↑ /* exterior */
                { }
                """,
                """
                class B(int value) { }

                class C(int value)
                    : B(  value  ) /* exterior */
                { }
                """
            );

    [Test]
    [TestArea(
        typeof(PrimaryConstructorBaseTypeSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment | TriviaKind.BlockComment
    )]
    public Task No_diagnostic_for_inline_spacing_or_fitting_lists_inside_multiline_hosts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IMarker { }

            class B(int first = 0, int second = 0, int third = 0) { }

            class C(
                int value
            )
                : B /* inline */ (value,  value, value),
                IMarker
            { }

            class Empty()
                : B // arguments
                    ()
            { }

            class Detached(int value)
                : B // arguments
                    (value)
            { }
            """
        );

    [Test]
    [TestArea(
        typeof(PrimaryConstructorBaseTypeSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.LineComment | TriviaKind.MultilineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_guarded_opener_and_boundary_comments_use_nested_entry_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                class B(int value) { }

                class Outer
                {
                    public class
                        C(int value)
                            : ↓B // type

                /* arguments
                  detail */ (value)↑
                    { }
                }
                """,
                """
                class B(int value) { }

                class Outer
                {
                    public class
                        C(int value)
                            : B // type
                                /* arguments
                                  detail */
                                (value)
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(PrimaryConstructorBaseTypeSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_attachment_preserves_multiline_type_and_argument_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .VerifyAsync(
                """
                interface IMarker { }

                class B<T>(int first, int second) { }

                class C(int value)
                    : ↓B<
                        int
                    >
                        (
                        first: value,
                        second: value
                    )↑,
                    IMarker
                { }
                """,
                """
                interface IMarker { }

                class B<T>(int first, int second) { }

                class C(int value)
                    : B<
                        int
                    >(
                        first: value,
                        second: value
                    ),
                    IMarker
                { }
                """
            );
}
