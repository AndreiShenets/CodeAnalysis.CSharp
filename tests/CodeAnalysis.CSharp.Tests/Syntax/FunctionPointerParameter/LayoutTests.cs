using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerParameter;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterSyntax),
            typeof(FunctionPointerParameterListSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant
        )
    ]
    public Task No_diagnostic_for_inline_separated_and_multiline_type_entries() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*<ref int, in int, ref readonly int, void> inline;

                    delegate*<
                        ref
                            int,
                        in
                            System.Tuple<
                                int
                            >,
                        void
                    > separated;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterSyntax),
            typeof(FunctionPointerParameterListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_type_uses_entry_continuation_without_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*<
                        ↓ref

                        int↑,
                        ↓in // keep
                                    long↑,
                        void
                    > callback;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<
                        ref
                            int,
                        in // keep
                            long,
                        void
                    > callback;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterSyntax),
            typeof(FunctionPointerParameterListSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_multiline_type_separates_from_modifiers_without_changing_type_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*<
                        ↓in System.Tuple<
                                int
                            >↑,
                        void
                    > callback;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<
                        in
                            System.Tuple<
                                int
                            >,
                        void
                    > callback;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(FunctionPointerParameterSyntax),
            typeof(FunctionPointerParameterListSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_excess_whitespace_at_modifiers_and_type() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*<↓ref  	 readonly  int↑, void> pointer;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<ref readonly int, void> pointer;
                }
                """
            );
}
