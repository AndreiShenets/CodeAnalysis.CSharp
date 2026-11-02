using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.InterfaceDeclaration;

public class HostTests
{
    [Test]
    [TestArea(
        typeof(InterfaceDeclarationSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_nested_continued_name_uses_structural_constraint_baseline() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface Outer
                {
                    public interface
                    Inner<T, U> : System.IDisposable
                    where T : class
                    where U : class { }
                }↑
                """,
                """
                interface Outer
                {
                    public interface
                        Inner<T, U>
                        : System.IDisposable
                            where T : class
                            where U : class
                    { }
                }
                """
            );

    [Test]
    [TestArea(
        typeof(InterfaceDeclarationSyntax),
        typeof(FileScopedNamespaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant
    )]
    public Task Fix_file_local_partial_interface_in_file_scoped_namespace() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                namespace N;

                ↓file partial interface I<T>
                where T : class;↑

                file partial interface I<T>;
                """,
                """
                namespace N;

                file partial interface I<T>
                    where T : class;

                file partial interface I<T>;
                """
            );

    [Test]
    [TestArea(
        typeof(MemberDeclarationSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.Multiline,
        Layout.Multiline,
        ExpectedAction.Normalize,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple,
        Trivia = TriviaKind.LineComment | TriviaKind.Documentation | TriviaKind.Literal,
        Gaps = Gap.NoBlankLines
    )]
    public Task Fix_member_starts_insert_required_gaps_and_preserve_child_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓interface I
                {
                void A();
                void B()
                    { } // trailing
                /// <summary>Exact documentation.</summary>
                string P => "literal";
                class Nested;
                int Q { get; }


                void C();
                }↑
                """,
                """
                interface I
                {
                    void A();

                    void B()
                    { } // trailing

                    /// <summary>Exact documentation.</summary>
                    string P => "literal";

                    class Nested;

                    int Q { get; }


                    void C();
                }
                """
            );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task No_diagnostic_for_compact_attribute_sequence_and_inline_spacing() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [System.Obsolete][System.CLSCompliant(false)] interface  I<T>  where T : class { }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.NotRelevant,
        Trivia = TriviaKind.Literal
    )]
    public Task No_diagnostic_when_multiline_attribute_is_outside_header_span() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            [
                System.Obsolete("unchanged")
            ]
            interface I<T> where T : class { }
            """
        );

    [Test]
    [TestArea(
        typeof(AttributeListSyntax),
        typeof(InterfaceDeclarationSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.NotRelevant,
        Items = ItemCount.Multiple
    )]
    public Task Fix_body_expansion_separates_attribute_sequence_without_changing_list_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .VerifyAsync(
                """
                ↓[System.Obsolete][System.CLSCompliant(false)] interface I { void M(); }↑
                """,
                """
                [System.Obsolete]
                [System.CLSCompliant(false)]
                interface I
                {
                    void M();
                }
                """
            );

    [Test]
    [TestArea(
        typeof(InterfaceDeclarationSyntax),
        typeof(ClassDeclarationSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.NoAction,
        WidthPosition.At,
        MaxLineLength = 38
    )]
    public Task No_diagnostic_when_enclosing_and_following_declarations_are_overlong() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(38)
            .VerifyAsync(
                """
                class
                    AnUnavoidablyLongContainingTypeName
                {
                    interface I<T> where T : class { }
                }

                class
                    AnUnavoidablyLongFollowingTypeName
                { }
                """
            );
}
