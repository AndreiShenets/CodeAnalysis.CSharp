using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.MemberBindingExpression;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(MemberBindingExpressionSyntax),
            typeof(ConditionalAccessExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_attached_simple_and_generic_binding_names() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C? Next => this;
                T Convert<T>() => default!;

                void M(C items)
                {
                    var next = items?.Next;
                    var converted = items?.Convert<int>();
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MemberBindingExpressionSyntax),
            typeof(ConditionalAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.LineComment,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_whitespace_only_dot_name_break_joins_and_protected_name_stays_at_dot_line_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                C FilterBy(int value) => this;

                void M(C items, int value)
                {
                    var joined =
                        items?↓.

                            FilterBy↑(value);

                    var guarded =
                        items?↓. // keep
                                FilterBy↑(value);
                }
            }
            """,
            """
            class C
            {
                C FilterBy(int value) => this;

                void M(C items, int value)
                {
                    var joined =
                        items?.FilterBy(value);

                    var guarded =
                        items?. // keep
                        FilterBy(value);
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(MemberBindingExpressionSyntax),
            typeof(ConditionalAccessExpressionSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_between_dot_and_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int? M(string value) => value?↓.	 Length↑;
            }
            """,
            """
            class C
            {
                int? M(string value) => value?.Length;
            }
            """
        );
}
