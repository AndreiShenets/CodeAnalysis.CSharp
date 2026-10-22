using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.PrimaryConstructorBaseType;

[Skip("All current test classes are temporarily skipped.")]
public class TriviaTests
{
    [Test]
    public Task Fix_trailing_line_comment_guards_compact_nonempty_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B(int value) { }
                class C(int value)
                    : B  // arguments

                  	
                (value)
                { }↑
                """,
                """
                class B(int value) { }
                class C(int value)
                    : B  // arguments
                        (value)
                { }
                """
            );

    [Test]
    public Task Fix_standalone_comment_precedes_protected_opener_at_entry_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B { }
                class C()
                    : B

                /* arguments
                  detail */ ()
                { }↑
                """,
                """
                class B { }
                class C()
                    : B
                        /* arguments
                          detail */
                        ()
                { }
                """
            );

    [Test]
    public Task Fix_multiline_trailing_guard_separates_following_code_preserving_comment_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B(int value) { }
                class C(int value)
                    : B /* attached
                 exact */ /* same line */ (value)
                { }↑
                """,
                """
                class B(int value) { }
                class C(int value)
                    : B /* attached
                 exact */ /* same line */
                        (value)
                { }
                """
            );

    [Test]
    public Task Fix_mixed_trailing_and_standalone_guards_removes_only_boundary_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B(int value) { }
                class C(int value)
                    : B /* type */ // trailing

                  // arguments

                (value)
                { }↑
                """,
                """
                class B(int value) { }
                class C(int value)
                    : B /* type */ // trailing
                        // arguments
                        (value)
                { }
                """
            );

    [Test]
    public Task No_diagnostic_for_inline_single_line_block_comment_guard() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class B(int value) { }
            class C(int value) : B /* arguments */ (value) { }
            """
        );

    [Test]
    public Task Fix_directive_barrier_preserves_exact_directives_and_disabled_text_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "↓class B(int value) { }\nclass C(int value)\n    : B\n\n \t#if FIRST  \r\n\n(value)\n  #else \r disabled\n\n #endif \r\n{ }↑",
                "class B(int value) { }\nclass C(int value)\n    : B\n \t#if FIRST  \r\n        (value)\n  #else \r disabled\n\n #endif \r\n{ }"
            );

    [Test]
    public Task Fix_directive_barrier_preserves_exact_directives_and_disabled_text_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "↓class B(int value) { }\nclass C(int value)\n    : B\n\n \t#if FIRST  \r\n disabled\n\n  #else \r\n\n(value)\n #endif \r\n{ }↑",
                "class B(int value) { }\nclass C(int value)\n    : B\n \t#if FIRST  \r\n disabled\n\n  #else \r\n        (value)\n #endif \r\n{ }"
            );
}
