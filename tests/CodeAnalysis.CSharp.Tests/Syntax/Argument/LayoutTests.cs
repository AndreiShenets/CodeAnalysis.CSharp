using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.Argument;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(ArgumentSyntax),
            typeof(ArgumentListSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_and_separated_named_and_ref_kind_arguments() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                void M(int value, ref int target, in int source, out int result)
                {
                    result = 0;
                    M(value: value, ref target, in source, out result);
                    M(value, ref target, source, out int declared);

                    M(
                        value:
                            value,
                        ref
                            target,
                        in source,
                        result:
                            out
                            result
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArgumentSyntax),
            typeof(ArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_separated_name_and_ref_kind_parts_keep_breaks_at_argument_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value, out int result)
                {
                    result = 0;

                    M(
                        ↓value:
                    value↑,
                        ↓result:

                        out
                            result↑
                    );
                }
            }
            """,
            """
            class C
            {
                void M(int value, out int result)
                {
                    result = 0;

                    M(
                        value:
                            value,
                        result:
                            out
                            result
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArgumentSyntax),
            typeof(ArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.Literal
        )
    ]
    public Task Fix_name_colon_moves_multiline_value_below_and_ref_kind_stays_with_value() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                static int[] items = [0];

                void M(string text, ref int target)
                {
                    M(
                        ↓text: @"first
            exact second line"↑,
                        ↓target: ref items[
                            0
                        ]↑
                    );

                    M(
                        "",
                        ref items[
                            0
                        ]
                    );
                }
            }
            """,
            """
            class C
            {
                static int[] items = [0];

                void M(string text, ref int target)
                {
                    M(
                        text:
                            @"first
            exact second line",
                        target:
                            ref items[
                                0
                            ]
                    );

                    M(
                        "",
                        ref items[
                            0
                        ]
                    );
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArgumentSyntax),
            typeof(ArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_missing_whitespace_between_name_modifier_and_value() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value, ref int target, in int source, out int result)
                {
                    result = 0;
                    M(↓value:value↑, ↓ref@target↑, ↓in@source↑, ↓result:out@result↑);
                }
            }
            """,
            """
            class C
            {
                void M(int value, ref int target, in int source, out int result)
                {
                    result = 0;
                    M(value: value, ref @target, in @source, result: out @result);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArgumentSyntax),
            typeof(ArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_excess_whitespace_between_name_modifier_and_value() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int value, ref int target, in int source, out int result)
                {
                    result = 0;
                    M(↓value:	 (value)↑, ↓ref  target↑, ↓in  source↑, ↓result:  out  result↑);
                }
            }
            """,
            """
            class C
            {
                void M(int value, ref int target, in int source, out int result)
                {
                    result = 0;
                    M(value: (value), ref target, in source, result: out result);
                }
            }
            """
        );
}
