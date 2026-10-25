using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.CompilationUnit;

public class TriviaTests
{
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.MultilineComment | TriviaKind.LineComment,
        Gaps = Gap.MultipleBlankLines,
        FinalNewline = FinalNewline.Absent
    )]
    public Task Fix_root_layout_aligns_eof_comments_preserving_file_edge_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """

                // File header.


                ↓using System; class A { }


                    /* final
                  exact */

                   // last↑
                """,
                """

                // File header.


                using System;

                class A { }


                /* final
                exact */

                // last
                """
            );
}
