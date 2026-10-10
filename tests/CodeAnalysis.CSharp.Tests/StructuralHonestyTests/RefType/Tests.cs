using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.RefType;

public class Tests
{
    [Test]
    public Task Fix_normalizes_ref_type_before_method_width_fallbacks() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(35)
            .VerifyAsync(
                """
                class C
                {
                    int value;
                    ↓public ref /* result
                    comment has a long final line */ readonly int M() => ref value;↑
                }
                """,
                """
                class C
                {
                    int value;
                    public ref /* result
                    comment has a long final line */
                        readonly int M() =>
                        ref value;
                }
                """
            );

    [Test]
    public Task Fix_independent_ref_type_in_semicolon_only_method() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                abstract class C
                {
                    ↓public abstract

                ref
                readonly

                int M();↑
                }
                """,
                """
                abstract class C
                {
                    public abstract

                ref
                        readonly
                        int M();
                }
                """
            );
}
