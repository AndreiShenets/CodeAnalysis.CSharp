using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorInitializer;

[Skip("All current test classes are temporarily skipped.")]
public class Tests
{
    [Test]
    public Task No_diagnostic_for_inline_and_both_separated_initializer_forms() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                C() : base() { }
                C(int x)
                    : this()
                { }
                C(string x) :
                    this()
                { }
            }
            """
        );

    [Test]
    public Task Fix_multiline_signature_preserves_short_this_argument_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    C(int x) { }
                    public C(
                int x, int y) : this(x) { }
                }↑
                """,
                """
                class C
                {
                    C(int x) { }
                    public C(
                        int x,
                        int y
                    )
                        : this(x)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_leading_colon_protected_keyword_and_standalone_comment_gaps() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public
                C()

                // initializer

                 : /* attached
                 interior */

                /* keyword
                  detail */ base() { }
                }↑
                """,
                """
                class C
                {
                    public
                        C()
                        // initializer
                        : /* attached
                 interior */
                        /* keyword
                          detail */
                        base()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_keyword_multiline_comment_preserves_exact_attached_interior_and_protected_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C : System.Exception
                {
                    C(string text) : base /* keyword
                  exact */ (text) { }
                }↑
                """,
                """
                class C : System.Exception
                {
                    C(string text)
                        : base /* keyword
                  exact */
                        (text)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_tabs_and_custom_size_keep_continued_name_initializer_and_body_flat() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithIndentStyle("tab")
            .WithIndentSize(3)
            .VerifyAsync(
                """
                ↓class C
                {
                    public
                C() : base() { }
                }↑
                """,
                """
                class C
                {
                	public
                		C()
                		: base()
                	{ }
                }
                """
            );

    [Test]
    public Task Fix_keyword_indentation_before_argument_width_preserves_short_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(32)
            .VerifyAsync(
                """
                ↓class C : System.Exception
                {
                    C(string value) :
                                                base(value)
                    { }
                }↑
                """,
                """
                class C : System.Exception
                {
                    C(string value) :
                        base(value)
                    { }
                }
                """
            );

    [Test]
    public Task Fix_width_separates_initializer_before_parameter_chopping() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(30)
            .VerifyAsync(
                """
                ↓class C
                {
                    public C(int value) : base() { }
                }↑
                """,
                """
                class C
                {
                    public C(int value)
                        : base()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_trailing_colon_and_protected_argument_opener() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    C() :

                base // arguments

                  () { }
                }↑
                """,
                """
                class C
                {
                    C() :
                        base // arguments
                        ()
                    { }
                }
                """
            );

    [Test]
    public Task Fix_continued_name_keeps_initializer_at_flat_continuation() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓class C
                {
                    public
                 C() : base() { }
                }↑
                """,
                """
                class C
                {
                    public
                        C()
                        : base()
                    { }
                }
                """
            );
}
