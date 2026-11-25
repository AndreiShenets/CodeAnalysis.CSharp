using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.FunctionPointerType;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(FunctionPointerTypeSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment
    )]
    public Task No_diagnostic_for_attached_and_guarded_function_pointers() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*<int, void> attached;

                    delegate* managed<int, void> managedPointer;

                    delegate* unmanaged[Cdecl]<int, void> unmanagedPointer;

                    delegate // keep
                        *<int, void> guardedStar;

                    delegate* // keep
                        managed<int, void> guardedConvention;

                    delegate* unmanaged[Cdecl] // keep
                        <int, void> guardedList;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(FunctionPointerTypeSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_whitespace_only_breaks_join_with_owned_separators() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    ↓delegate
                        *
                        <int, void>↑ attached;

                    ↓delegate*

                    managed
                        <int, void>↑ managedPointer;

                    ↓delegate*
                        unmanaged[Cdecl]<int, void>↑ unmanagedPointer;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<int, void> attached;

                    delegate* managed<int, void> managedPointer;

                    delegate* unmanaged[Cdecl]<int, void> unmanagedPointer;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(FunctionPointerTypeSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_guarded_parts_use_type_baseline_plus_one_without_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    ↓delegate // first

                    *<int, void>↑ star;

                    ↓delegate* // second
                                managed // third
                    <int, void>↑ successive;
                }
                """,
                """
                unsafe class C
                {
                    delegate // first
                        *<int, void> star;

                    delegate* // second
                        managed // third
                        <int, void> successive;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(FunctionPointerTypeSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.MissingWhitespace,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_missing_whitespace_at_asterisk_calling_convention_and_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    delegate*<void> plain;
                    ↓delegate*managed<int, void>↑ managed;
                    ↓delegate*unmanaged[Cdecl]<void>↑ unmanaged;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<void> plain;
                    delegate* managed<int, void> managed;
                    delegate* unmanaged[Cdecl]<void> unmanaged;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(FunctionPointerTypeSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ExcessWhitespace,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_excess_whitespace_at_asterisk_calling_convention_and_parameters() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    ↓delegate  	 *  <void>↑ plain;
                    ↓delegate  *  managed  <int, void>↑ managed;
                    ↓delegate  *  unmanaged[Cdecl]  <void>↑ unmanaged;
                }
                """,
                """
                unsafe class C
                {
                    delegate*<void> plain;
                    delegate* managed<int, void> managed;
                    delegate* unmanaged[Cdecl]<void> unmanaged;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(FunctionPointerTypeSyntax),
        typeof(FieldDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        ExplicitUniqueAttribute = "Multiline parameters after a guarded calling convention"
    )]
    public Task Fix_guarded_calling_convention_places_parameter_list_relative_to_convention() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            unsafe class C
            {
                delegate* // keep
                    managed↓<int,
                    void>↑ f;
            }
            """,
            """
            unsafe class C
            {
                delegate* // keep
                    managed<
                        int,
                        void
                    > f;
            }
            """
        );
}
