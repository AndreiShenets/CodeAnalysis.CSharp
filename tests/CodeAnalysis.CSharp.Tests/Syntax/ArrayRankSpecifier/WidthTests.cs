using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrayRankSpecifier;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(ArrayCreationExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            Items = ItemCount.Single,
            MaxLineLength = 51
        )
    ]
    public Task No_diagnostic_for_sized_rank_line_exactly_at_limit() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(51)
            .VerifyAsync(
                """
                class C
                {
                    byte[] M(int headerLength, int payloadLength)
                    {
                        byte[] buffer =
                            new byte[headerLength + payloadLength];

                        return buffer;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(ArrayCreationExpressionSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 50
        )
    ]
    public Task Fix_sized_rank_line_one_above_limit_chops_sizes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    byte[] M(int headerLength, int payloadLength)
                    {
                        byte[] buffer =
                            new byte↓[headerLength + payloadLength]↑;

                        return buffer;
                    }
                }
                """,
                """
                class C
                {
                    byte[] M(int headerLength, int payloadLength)
                    {
                        byte[] buffer =
                            new byte[
                                headerLength + payloadLength
                            ];

                        return buffer;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            Items = ItemCount.Single,
            MaxLineLength = 51
        )
    ]
    public Task Fix_inline_value_moves_below_equals_before_rank_chops() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(51)
            .VerifyAsync(
                """
                class C
                {
                    byte[] M(int headerLength, int payloadLength)
                    {
                        byte[] buffer ↓= new byte[headerLength + payloadLength]↑;

                        return buffer;
                    }
                }
                """,
                """
                class C
                {
                    byte[] M(int headerLength, int payloadLength)
                    {
                        byte[] buffer =
                            new byte[headerLength + payloadLength];

                        return buffer;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ArrayRankSpecifierSyntax),
            typeof(TypeOfExpressionSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            Items = ItemCount.Multiple,
            MaxLineLength = 30
        )
    ]
    public Task No_diagnostic_for_overlong_omitted_size_rank() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                class VeryLongTypeNameForWidth
                {
                }

                class C
                {
                    System.Type type =
                        typeof(VeryLongTypeNameForWidth[,,]);
                }
                """
            );
}
