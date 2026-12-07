using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.PointerType;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(PointerTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task No_diagnostic_for_attached_nested_guarded_and_multiline_element_pointers() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    int* attached;


                    void** nested;

                    int // keep
                        * guarded;

                    int* // first
                        * // second
                        * successive;

                    System.Collections.Generic.KeyValuePair<
                        int,
                        long
                    >* multilineElement;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PointerTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_asterisk_breaks_join_without_separator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    ↓int
                        *↑ first;

                    ↓void
                    *

                    *↑ second;

                    ↓System.Collections.Generic.KeyValuePair<
                        int,
                        long
                    >
                        *↑ third;
                }
                """,
                """
                unsafe class C
                {
                    int* first;

                    void** second;

                    System.Collections.Generic.KeyValuePair<
                        int,
                        long
                    >* third;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PointerTypeSyntax),
            typeof(FieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_guarded_asterisks_use_type_baseline_plus_one() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithAllowUnsafe()
            .VerifyAsync(
                """
                unsafe class C
                {
                    ↓int // keep
                    *↑ first;

                    ↓int // first

                            * // second
                    *↑ second;

                    ↓int
                        * // keep
                    *↑ third;

                    ↓System.Collections.Generic.KeyValuePair<
                        int,
                        long
                    > // keep
                                *↑ fourth;
                }
                """,
                """
                unsafe class C
                {
                    int // keep
                        * first;

                    int // first
                        * // second
                        * second;

                    int* // keep
                        * third;

                    System.Collections.Generic.KeyValuePair<
                        int,
                        long
                    > // keep
                        * fourth;
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(PointerTypeSyntax),
            typeof(VariableDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_before_pointer_asterisks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            unsafe class C
            {
                ↓int	 *↑ value;
                ↓int*  *↑ nested;
            }
            """,
            """
            unsafe class C
            {
                int* value;
                int** nested;
            }
            """
        );
}
