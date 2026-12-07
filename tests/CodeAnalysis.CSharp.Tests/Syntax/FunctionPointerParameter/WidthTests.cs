using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerParameter;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterSyntax),
            typeof(FunctionPointerParameterListSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 56
        )
    ]
    public Task No_diagnostic_for_entry_line_exactly_at_width_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .WithMaxLineLength(56)
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*<
                        ref readonly System.Threading.CancellationToken,
                        void
                    >
                        callback;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterSyntax),
            typeof(FunctionPointerParameterListSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 55,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_type_moves_below_wide_modifiers_and_narrow_modifier_keeps_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .WithMaxLineLength(55)
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*<
                        ↓ref readonly System.Threading.CancellationToken↑,
                        ref System.Collections.Specialized.StringCollection,
                        void
                    >
                        callback;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<
                        ref readonly
                            System.Threading.CancellationToken,
                        ref System.Collections.Specialized.StringCollection,
                        void
                    >
                        callback;
                }
                """
            );
}
