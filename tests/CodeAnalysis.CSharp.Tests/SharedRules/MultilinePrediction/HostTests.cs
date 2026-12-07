using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SharedRules.MultilinePrediction;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(CastExpressionSyntax),
            typeof(EqualsValueClauseSyntax),
            AssertionKind.Fix,
            Trigger.ChildExpansion,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.NotRelevant
        )
    ]
    public Task Fix_equals_value_moves_unsupported_wrappers_with_expanding_chains_below_equals_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using System.Linq;

            class C
            {
                object M(int[] items)
                {
                    object cast ↓= (object)items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).First()↑;

                    bool negated ↓= !items.Where(x => x > 0).Select(x => x * 2).OrderBy(x => x).Any()↑;

                    return negated ? cast : null;
                }
            }
            """,
            """
            using System.Linq;

            class C
            {
                object M(int[] items)
                {
                    object cast =
                        (object)items.Where(x => x > 0)
                            .Select(x => x * 2)
                            .OrderBy(x => x)
                            .First();

                    bool negated =
                        !items.Where(x => x > 0)
                            .Select(x => x * 2)
                            .OrderBy(x => x)
                            .Any();

                    return negated ? cast : null;
                }
            }
            """
        );
}
