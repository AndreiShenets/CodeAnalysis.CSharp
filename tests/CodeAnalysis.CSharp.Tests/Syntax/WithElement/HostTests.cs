using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// WithElementSyntax (C# 15 collection arguments) is experimental in Roslyn 5.9.
#pragma warning disable RSEXPERIMENTAL006

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WithElement;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(WithElementSyntax),
        typeof(CollectionExpressionSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_predicted_multiline_argument_list_expands_collection_in_one_fix() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .VerifyAsync(
                """
                using System.Collections.Generic;

                class C
                {
                    static int M(System.Func<int, int> f) => 0;

                    List<int> values =
                        ↓[with(capacity: M(x => { return x; })), 1]↑;
                }
                """,
                """
                using System.Collections.Generic;

                class C
                {
                    static int M(System.Func<int, int> f) => 0;

                    List<int> values =
                        [
                            with(
                                capacity:
                                    M(
                                        x =>
                                        {
                                            return x;
                                        }
                                    )
                            ),
                            1
                        ];
                }
                """
            );
}
