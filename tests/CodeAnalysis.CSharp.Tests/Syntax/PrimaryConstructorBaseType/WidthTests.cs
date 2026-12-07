using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PrimaryConstructorBaseType;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(PrimaryConstructorBaseTypeSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_required_join_precedes_width_and_keeps_fitting_arguments_compact() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class B(int value) { }

                class C(int value)
                    : ↓B
                                                                (value)↑
                { }
                """,
                """
                class B(int value) { }

                class C(int value)
                    : B(value)
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArgumentListSyntax),
            typeof(PrimaryConstructorBaseTypeSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_join_that_exceeds_width_delegates_argument_chopping_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class LongBase(int x, int y) { }

                class C(int value)
                    : ↓LongBase
                        (value + value, value + value)↑
                { }
                """,
                """
                class LongBase(int x, int y) { }

                class C(int value)
                    : LongBase(
                        value + value,
                        value + value
                    )
                { }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PrimaryConstructorBaseTypeSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 40,
            Items = ItemCount.Empty
        )
    ]
    public Task No_diagnostic_for_unavoidable_base_type_width_with_empty_arguments() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                class UnavoidablyLongBaseTypeIdentifier
                { }

                class C()
                    : UnavoidablyLongBaseTypeIdentifier()
                { }
                """
            );
}
