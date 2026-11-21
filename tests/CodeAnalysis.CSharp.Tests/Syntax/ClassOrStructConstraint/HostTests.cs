using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ClassOrStructConstraint;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(ClassOrStructConstraintSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_question_joins_and_every_inline_host_stays_inline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            #nullable enable
            [System.Obsolete] class Attributed<T> where T : ↓class
                ?↑ { }

            struct S<T> where T : ↓class
                ?↑ { }

            interface I<T> where T : ↓class
                ?↑ { }

            record R<T> where T : ↓class
                ?↑;

            delegate void D<T>() where T : ↓class
                ?↑;

            class Methods
            {
                void M<T>() where T : ↓class
                    ?↑ { }

                void Outer()
                {
                    void Local<T>() where T : ↓class
                        ?↑ { }
                }
            }

            static class Extensions
            {
                extension<T>(T value) where T : ↓class
                    ?↑ { }
            }
            """,
            """
            #nullable enable
            [System.Obsolete] class Attributed<T> where T : class? { }

            struct S<T> where T : class? { }

            interface I<T> where T : class? { }

            record R<T> where T : class?;

            delegate void D<T>() where T : class?;

            class Methods
            {
                void M<T>() where T : class? { }

                void Outer()
                {
                    void Local<T>() where T : class? { }
                }
            }

            static class Extensions
            {
                extension<T>(T value) where T : class? { }
            }
            """
        );
}
