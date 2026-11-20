using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

// WithElementSyntax (C# 15 collection arguments) is experimental in Roslyn 5.9.
#pragma warning disable RSEXPERIMENTAL006

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.WithElement;

public class LayoutTests
{
    [Test]
    [TestArea(
        typeof(WithElementSyntax),
        typeof(CollectionExpressionSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant
    )]
    public Task No_diagnostic_for_attached_inline_spaced_and_empty_argument_lists() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .VerifyAsync(
                """
                using System.Collections.Generic;

                class C
                {
                    List<int> attached = [with(capacity: 10), 1];
                    List<int> spaced = [with  (capacity: 10), 1];
                    List<int> empty = [with(), 1];
                }
                """
            );

    [Test]
    [TestArea(
        typeof(WithElementSyntax),
        typeof(CollectionExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_whitespace_only_opener_break_joins_without_expanding_collection() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .VerifyAsync(
                """
                using System.Collections.Generic;

                class C
                {
                    List<int> compact = [↓with
                        (capacity: 10)↑, 1];

                    List<int> chopped =
                        [
                            ↓with

                            (capacity: 10)↑,
                            1
                        ];
                }
                """,
                """
                using System.Collections.Generic;

                class C
                {
                    List<int> compact = [with(capacity: 10), 1];

                    List<int> chopped =
                        [
                            with(capacity: 10),
                            1
                        ];
                }
                """
            );

    [Test]
    [TestArea(
        typeof(WithElementSyntax),
        typeof(CollectionExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.LineComment,
        Gaps = Gap.SingleBlankLine
    )]
    public Task Fix_guarded_opener_uses_with_baseline_plus_one_and_removes_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithLanguageVersion(LanguageVersion.Preview)
            .VerifyAsync(
                """
                using System.Collections.Generic;

                class C
                {
                    List<int> values =
                        [
                            ↓with // guard

                            (capacity: 10)↑,
                            1
                        ];
                }
                """,
                """
                using System.Collections.Generic;

                class C
                {
                    List<int> values =
                        [
                            with // guard
                                (capacity: 10),
                            1
                        ];
                }
                """
            );

    [Test]
    [TestArea(
        typeof(WithElementSyntax),
        typeof(CollectionExpressionSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "C# 14 language version"
    )]
    public Task Fix_opener_join_applies_when_language_version_lacks_collection_arguments()
    {
        CSharpCodeFixTest<StructuralHonestyAnalyzer, StructuralHonestyFixProvider, DefaultVerifier> test =
            T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
                .WithLanguageVersion(LanguageVersion.CSharp14);

        DiagnosticResult unsupported =
            DiagnosticResult.CompilerError("CS8652")
                .WithSpan(5, 25, 5, 29)
                .WithArguments("collection expression arguments");

        test.ExpectedDiagnostics.Add(unsupported);
        test.FixedState.ExpectedDiagnostics.Add(unsupported);

        return test.VerifyAsync(
            """
            using System.Collections.Generic;

            class C
            {
                List<int> values = [↓with
                    (capacity: 10)↑, 1];
            }
            """,
            """
            using System.Collections.Generic;

            class C
            {
                List<int> values = [with(capacity: 10), 1];
            }
            """
        );
    }
}
