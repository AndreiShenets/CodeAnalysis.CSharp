using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.ConstructorInitializer;

[Skip("Historical multi-owner composition: #267/#268 with #272/#264. Re-enable after separate composed-layout review; owner-only coverage is in Syntax/ConstructorInitializer.")]
public class Tests
{
    [Test]
    public Task Fix_multiline_signature_preserves_short_this_argument_list() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
    public Task Fix_tabs_and_custom_size_keep_continued_name_initializer_and_body_flat() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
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
}
