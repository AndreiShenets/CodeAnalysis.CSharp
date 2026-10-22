using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.PrimaryConstructorBaseType;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task Fix_joins_separated_type_and_nonempty_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B(int value) { }
                class C(int value)
                    : B
                        (value)
                { }↑
                """,
                """
                class B(int value) { }
                class C(int value)
                    : B(value)
                { }
                """
            );

    [Test]
    public Task Diagnostic_for_whitespace_only_type_opener_separation() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            ↓class B { }
            class C()
                : B
                    ()
            { }↑
            """
        );

    [Test]
    public Task Fix_joins_empty_arguments_across_blank_and_whitespace_only_lines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B { }
                class C()
                    : B

                  	

                ()
                { }↑
                """,
                """
                class B { }
                class C()
                    : B()
                { }
                """
            );

    [Test]
    public Task Fix_joins_record_class_primary_base_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record class B(int Value);
                record class C(int Value)
                    : B
                (Value);↑
                """,
                """
                record class B(int Value);
                record class C(int Value)
                    : B(Value);
                """
            );

    [Test]
    public Task Fix_joins_implicit_record_class_empty_arguments() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record B;
                record C()
                    : B
                    ();↑
                """,
                """
                record B;
                record C()
                    : B();
                """
            );

    [Test]
    public Task No_diagnostic_for_compact_arguments_with_multiple_base_entries() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface IFirst { }
            interface ISecond { }
            class B(int value) { }
            class C(int value)
                : B /* inline */ (value),
                IFirst,
                ISecond
            { }
            """
        );

    [Test]
    public Task No_diagnostic_for_compact_protected_empty_arguments() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class B { }
            class C()
                : B // arguments
                    ()
            { }
            """
        );

    [Test]
    public Task No_diagnostic_for_compact_protected_nonempty_arguments_after_multiline_header() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class B(int value) { }
            class C(
                int value
            )
                : B // arguments
                    (value)
            { }
            """
        );

    [Test]
    public Task Fix_protected_opener_uses_entry_continuation_after_nested_continued_name() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class B(int value) { }
                class Outer
                {
                    public
                        class C(int value)
                        : B // arguments
                (value)
                    { }
                }↑
                """,
                """
                class B(int value) { }
                class Outer
                {
                    public
                        class C(int value)
                        : B // arguments
                            (value)
                    { }
                }
                """
            );
}
