using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PrimaryConstructorBaseType;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(PrimaryConstructorBaseTypeSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_fitting_arguments_in_multiline_header_and_base_list() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IMarker { }

            class B(int first, int second, int third) { }

            class C(
                int value
            )
                : B(value, value, value),
                    IMarker
            { }
            """
        );

    [Test]
    [
        TestArea(
            typeof(PrimaryConstructorBaseTypeSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_opener_uses_nested_entry_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                class B(int value) { }

                class Outer
                {
                    public class
                        C(int value)
                            : ↓B // arguments
                (value)↑
                    { }
                }
                """,
                """
                class B(int value) { }

                class Outer
                {
                    public class
                        C(int value)
                            : B // arguments
                                (value)
                    { }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PrimaryConstructorBaseTypeSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_attachment_preserves_multiline_type_and_argument_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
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

    [Test]
    [
        TestArea(
            typeof(PrimaryConstructorBaseTypeSyntax),
            typeof(BaseListSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_before_argument_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class B(int x) { }

            class C(int x) : ↓B 	(x)↑ { }
            """,
            """
            class B(int x) { }

            class C(int x) : B(x) { }
            """
        );
}
