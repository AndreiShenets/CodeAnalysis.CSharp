using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.UsingDirective;

public class WidthTests
{
    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 32
        )
    ]
    public Task No_diagnostic_for_overlong_nonalias_imports_including_global_and_static_forms() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                global using System.Collections.Specialized;
                global using static System.Globalization.CultureInfo;
                using System.Collections.Generic;
                using static System.Threading.Thread;
                """
            );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.At,
            MaxLineLength = 44
        )
    ]
    public Task No_diagnostic_for_alias_at_maximum_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                using Name = System.Collections.Specialized;
                """
            );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 43
        )
    ]
    public Task Fix_alias_one_character_over_width_moves_only_the_intact_target() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(43)
            .VerifyAsync(
                """
                ↓using Name = System.Collections.Specialized;↑
                """,
                """
                using Name =
                    System.Collections.Specialized;
                """
            );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.Above,
            MaxLineLength = 41,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_semicolon_joins_before_continued_alias_width_measurement() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(41)
            .VerifyAsync(
                """
                ↓using
                    Name = System.Collections.Specialized

                        ;↑
                """,
                """
                using
                    Name =
                        System.Collections.Specialized;
                """
            );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 40,
            Trivia = TriviaKind.BlockComment | TriviaKind.LineComment
        )
    ]
    public Task Fix_alias_width_includes_boundary_and_trailing_comments_without_moving_them() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(40)
            .VerifyAsync(
                """
                ↓using Name = /* target */ System.String;↑ // import target
                """,
                """
                using Name = /* target */
                    System.String; // import target
                """
            );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 32
        )
    ]
    public Task Fix_alias_target_moves_once_without_splitting_an_unavoidably_overlong_target() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓global using Items = System.Collections.Specialized.StringCollection;↑
                """,
                """
                global using Items =
                    System.Collections.Specialized.StringCollection;
                """
            );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.OverWidth,
            Layout.Multiline,
            ExpectedAction.NoAction,
            WidthPosition.Above,
            MaxLineLength = 32
        )
    ]
    public Task
        No_diagnostic_for_already_separated_or_authored_leading_equals_targets_and_unavoidably_overlong_alias_header() =>
            StructuralHonestyAnalyzer.CreateTest()
                .WithMaxLineLength(32)
                .VerifyAsync(
                    """
                    using LongAliasWithAnIntentionallyLongName =
                        System.Collections.Specialized;
                    using Text
                        = System.Collections.Specialized;
                    """
                );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(NamespaceDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.OverWidth,
            Layout.SingleLine,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 44
        )
    ]
    public Task Fix_alias_width_includes_nested_host_indentation_and_uses_its_continuation_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(44)
            .VerifyAsync(
                """
                namespace Outer
                {
                    namespace Inner
                    {
                        ↓using Name = System.Collections.Specialized;↑
                    }
                }
                """,
                """
                namespace Outer
                {
                    namespace Inner
                    {
                        using Name =
                            System.Collections.Specialized;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(UsingDirectiveSyntax),
            typeof(CompilationUnitSyntax),
            AssertionKind.Fix,
            Trigger.JoinableBreak,
            Layout.Multiline,
            ExpectedAction.Expand,
            WidthPosition.Above,
            MaxLineLength = 60
        )
    ]
    public Task Fix_joinable_alias_qualified_break_places_overlong_target_and_type_arguments_in_one_pass() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .WithMaxLineLength(60)
            .VerifyAsync(
                """
                ↓using Route = global
                    ::System.Collections.Generic.IReadOnlyList<global::System.String>;↑
                """,
                """
                using Route =
                    global::System.Collections.Generic.IReadOnlyList<
                        global::System.String
                    >;
                """
            );
}
