using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonesty.MethodDeclaration.Body;

public class StructuralHonestyMethodDeclarationBodyTests
{
    [Test]
    public Task MethodDeclarationBody_not_trigger_if_empty() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2) { }
            }
            """
        );

    [Test]
    public Task MethodDeclarationBody_not_trigger_if_properly_formatted() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                {
                }
            }
            """
        );

    [Test]
    public Task MethodDeclarationBody_triggers_if_not_empty() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) { Do(); }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2) 
            { Do(); 
            }

                static void Do() { }
            }
            """
        );

    [Test]
    public Task MethodDeclarationBody_triggers_if_not_open_brace_leading_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2)/*multi
                line*/{ }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2)/*multi
                line*/
            { 
            }

                static void Do() { }
            }
            """
        );

    [Test]
    public Task MethodDeclarationBody_triggers_if_not_open_brace_trailing_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) {/*multi
                line*/ }↑

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2) 
            {/*multi
                line*/ 
            }

                static void Do() { }
            }
            """
        );

    // MethodDeclarationBody_triggers_if_not_close_brace_leading_comment is not possible because
    // either all method declaration is multiline 
    // or trivial is connected to the open brace as trailing

    [Test]
    public Task MethodDeclarationBody_triggers_if_not_close_brace_trailing_multiline_comment() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) { }↑ /*multi
            line*/

                static void Do() { }
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2) 
            { 
            } /*multi
            line*/

                static void Do() { }
            }
            """
        );

    [Test]
    public Task MethodDeclarationBody_not_trigger_if_not_close_brace_trailing_comment() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            class C
            {
                private static void M<T>(T param1, T param2) { } // comment

                static void Do() { }
            }
            """
        );

    [Test]
    public Task MethodDeclarationBody_triggers_with_max_length() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                class C
                {
                    ↓private static void M<T>(T param1, T param2) { }↑
                }
                """,
                """
                class C
                {
                    private static void M<T>(T param1, T param2) 
                { 
                }
                }
                """
            );

    [Test]
    public Task MethodDeclarationBody_triggers_when_partially_formatted_close_brace_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2) {
                }↑
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2) 
            {
                }
            }
            """
        );

    [Test]
    public Task MethodDeclarationBody_triggers_when_partially_formatted_open_brace_on_new_line() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓private static void M<T>(T param1, T param2)
                { }↑
            }
            """,
            """
            class C
            {
                private static void M<T>(T param1, T param2)
                { 
            }
            }
            """
        );
}
