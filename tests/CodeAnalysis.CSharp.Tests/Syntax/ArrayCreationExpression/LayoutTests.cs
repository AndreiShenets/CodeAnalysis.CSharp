using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ArrayCreationExpression;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(ArrayCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_compact_separated_empty_and_canonical_multiline_initializers() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                int[] compact = new int[] { 1, 2 };

                int[] separatedEmpty =
                    new int[]
                    { };

                int[] multiline =
                    new int[]
                    {
                        1,
                        2
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrayCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_multiline_initializer_starts_own_line_at_creation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] trailing =
                    ↓new int[] {
                        1
                    }↑;

                int[] separated =
                    ↓new int[]

                        {
                        1
                    }↑;
            }
            """,
            """
            class C
            {
                int[] trailing =
                    new int[]
                    {
                        1
                    };

                int[] separated =
                    new int[]
                    {
                        1
                    };
            }
            """
        );

    [Test]
    [TestArea(
        typeof(ArrayCreationExpressionSyntax),
        typeof(EqualsValueClauseSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant
    )]
    public Task Fix_predicted_multiline_initializer_starts_own_line_at_creation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                int[] values =
                    ↓new int[] { 10000, 20000, 30000, 40000, 50000, 60000, 70000 }↑;
            }
            """,
            """
            class C
            {
                int[] values =
                    new int[]
                    {
                        10000,
                        20000,
                        30000,
                        40000,
                        50000,
                        60000,
                        70000
                    };
            }
            """
        );
}
