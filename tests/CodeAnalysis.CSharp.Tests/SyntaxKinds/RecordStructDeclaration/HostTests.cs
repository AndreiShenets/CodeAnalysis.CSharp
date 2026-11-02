using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.SyntaxKinds.RecordStructDeclaration;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(MemberDeclarationSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.Literal | TriviaKind.Documentation | TriviaKind.LineComment,
        Gaps = Gap.NoBlankLines,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_member_starts_and_required_gaps_preserve_child_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct R
                {
                const string text = "literal";
                void M()
                    { } // trailing
                /// <summary>Exact documentation.</summary>
                [System.Obsolete] string P => text;


                int other;
                }↑
                """,
                """
                record struct R
                {
                    const string text = "literal";

                    void M()
                    { } // trailing

                    /// <summary>Exact documentation.</summary>
                    [System.Obsolete] string P => text;


                    int other;
                }
                """
            );

    [Test]
    [TestArea(
        typeof(MemberDeclarationSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_inline_explicit_members_and_optional_post_brace_semicolon() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓record struct Pair { public int First; public int Second; };↑
                """,
                """
                record struct Pair
                {
                    public int First;
                    public int Second;
                };
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(FileScopedNamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_file_local_readonly_partial_section_in_file_scoped_namespace() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                namespace N;

                ↓file readonly partial record struct R<T>(T Value)
                where T : class;↑

                file readonly partial record struct R<T>;
                """,
                """
                namespace N;

                file readonly partial record struct R<T>(T Value)
                    where T : class;

                file readonly partial record struct R<T>;
                """
            );

    [Test]
    [TestArea(
        typeof(RecordDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task Fix_nested_continued_name_uses_structural_not_authored_baselines() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                namespace N
                {
                    class Outer
                    {
                        ↓public readonly record struct
                R<T, U>
                where T : class
                where U : struct;↑
                    }
                }
                """,
                """
                namespace N
                {
                    class Outer
                    {
                        public readonly record struct
                            R<T, U>
                                where T : class
                                where U : struct;
                    }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Single,
        Trivia = TriviaKind.Literal,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task No_diagnostic_multiline_attribute_does_not_expand_header_or_synthesized_members() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.Obsolete("unchanged")
            ]
            readonly record struct R<T>(T Value) where T : class { };
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(RecordDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        ExplicitUniqueAttribute = "RecordStructDeclaration"
    )]
    public Task No_diagnostic_for_compact_attributes_and_preserved_body_terminator_forms() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.Obsolete][System.Serializable] record struct R<T> where T : class { }
            record struct S(int Value);
            record struct T { };
            record struct U(int Value) { }
            record struct V;
            """
        );
}
