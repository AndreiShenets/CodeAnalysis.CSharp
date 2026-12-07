using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrayRankSpecifier;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(StackAllocArrayCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_stackalloc_sized_rank_chops_at_creation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                void M(int length)
                {
                    System.Span<int> values =
                        stackalloc int↓[length
                    ]↑;
                }
            }
            """,
            """
            class C
            {
                void M(int length)
                {
                    System.Span<int> values =
                        stackalloc int[
                            length
                        ];
                }
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(TypeArgumentListSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Empty,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_guarded_omitted_size_closer_uses_type_argument_entry_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                System.Collections.Generic.List<
                    int↓[ // keep
                            ]↑
                > value;
            }
            """,
            """
            class C
            {
                System.Collections.Generic.List<
                    int[ // keep
                    ]
                > value;
            }
            """
        );
}
