using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.TupleType;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(MethodDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_return_tuple_chops_at_separated_return_type_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓public (int First,
                    long Second) M() => default;↑
            }
            """,
            """
            class C
            {
                public
                    (
                        int First,
                        long Second
                    )
                    M()
                        => default;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(TypeArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_type_argument_tuple_chops_at_entry_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.List↓<(int,
                    long)>↑ values;
            }
            """,
            """
            class C
            {
                System.Collections.Generic.List<
                    (
                        int,
                        long
                    )
                > values;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(TypeOfExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_multiline_typeof_tuple_moves_below_open_paren_at_content_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Type type =
                    ↓typeof((int,
                long))↑;
            }
            """,
            """
            class C
            {
                System.Type type =
                    typeof(
                        (
                            int,
                            long
                        )
                    );
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(TupleTypeSyntax),
            typeof(UsingDirectiveSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task Fix_alias_target_tuple_elements_align_to_alias_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using Pair
                = ↓(
                        int First,
                  int Second
                )↑;
            """,
            """
            using Pair
                = (
                    int First,
                    int Second
                );
            """
        );
}
