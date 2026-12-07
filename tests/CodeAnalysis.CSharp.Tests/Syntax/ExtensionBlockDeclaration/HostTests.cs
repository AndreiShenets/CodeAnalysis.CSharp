using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.ExtensionBlockDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(MemberDeclarationSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia =
                TriviaKind.Literal
                | TriviaKind.Documentation
                | TriviaKind.LineComment,
            Gaps = Gap.NoBlankLines
        )
    ]
    public Task Fix_member_starts_preserve_child_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    ↓extension(string value)
                    {
                public string Quoted() => "literal" + value;
                public void M()
                    { } // trailing
                // property
                /// <summary>Preserved documentation.</summary>
                [System.Obsolete] public int Size => value.Length;


                public bool IsEmpty() => value.Length == 0;
                    }↑
                }
                """,
                """
                static class Extensions
                {
                    extension(string value)
                    {
                        public string Quoted() => "literal" + value;

                        public void M()
                        { } // trailing

                        // property
                        /// <summary>Preserved documentation.</summary>
                        [System.Obsolete] public int Size => value.Length;


                        public bool IsEmpty() => value.Length == 0;
                    }
                }
                """
            );

    [Test]
    [
        TestArea(
            typeof(ExtensionBlockDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple,
            Trivia = TriviaKind.LineComment
        )
    ]
    public Task Fix_nested_namespace_host_supplies_declaration_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                namespace N
                {
                    static class Extensions
                    {
                        ↓extension<T, U> // receiver
                    ((T, U) value)
                    where T : class
                    where U : class
                    { }↑
                    }
                }
                """,
                """
                namespace N
                {
                    static class Extensions
                    {
                        extension<T, U> // receiver
                            ((T, U) value)
                            where T : class
                            where U : class
                        { }
                    }
                }
                """
            );

    // Supported descendants format through ordinary traversal of an otherwise canonical extension.
    [Test]
    [
        TestArea(
            typeof(TypeParameterConstraintClauseSyntax),
            typeof(ExtensionBlockDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_method_section_remains_reachable_under_unconstrained_extension() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>
            .CreateTest()
            .VerifyAsync(
                """
                static class Extensions
                {
                    extension(string value)
                    {
                        ↓public T Create<T>()
                    where T : new() => new T();↑
                    }
                }
                """,
                """
                static class Extensions
                {
                    extension(string value)
                    {
                        public T Create<T>()
                            where T : new()
                            => new T();
                    }
                }
                """
            );
}
