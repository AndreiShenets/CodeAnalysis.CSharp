using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.SwitchSection;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(SwitchSectionSyntax),
            typeof(SwitchStatementSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 63
        )
    ]
    public Task Fix_moved_statement_measures_width_at_the_statement_level() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(63)
            .VerifyAsync(
                """
                using System.Collections.Generic;

                class C
                {
                    void M(List<int> hops, string s, int i)
                    {
                        switch (i)
                        {
                            ↓case 1: hops.Add(Compute(s.Length, s.Length, s.Length)); break;↑
                        }
                    }

                    int Compute(int a, int b, int c) => a;
                }
                """,
                """
                using System.Collections.Generic;

                class C
                {
                    void M(List<int> hops, string s, int i)
                    {
                        switch (i)
                        {
                            case 1:
                                hops.Add(
                                    Compute(s.Length, s.Length, s.Length)
                                );

                                break;
                        }
                    }

                    int Compute(int a, int b, int c) => a;
                }
                """
            );
}
