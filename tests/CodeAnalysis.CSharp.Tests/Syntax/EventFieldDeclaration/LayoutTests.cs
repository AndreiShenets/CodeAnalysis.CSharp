using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EventFieldDeclaration;

public class LayoutTests
{
    [Test]
    [
        TestArea(
            typeof(EventFieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_inline_boundaries_and_compact_attributes() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            using System;

            class C
            {
                [Obsolete] public event Action First = null;
                event System.Action Third;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EventFieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Gaps = Gap.SingleBlankLine
        )
    ]
    public Task Fix_modifier_event_keyword_and_declaration_continuations_and_standalone_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓public

              static
                        event

              System.Action Changed

                        ;↑
            }
            """,
            """
            class C
            {
                public
                    static
                    event
                    System.Action Changed
                ;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(VariableDeclarationSyntax),
            typeof(EventFieldDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.MultilineComment
        )
    ]
    public Task Fix_declaration_start_after_event_keyword_comment_without_editing_child_interior() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            interface I
            {
                ↓event /* event
              exact */ System.Action Changed;↑
            }
            """,
            """
            interface I
            {
                event /* event
              exact */
                    System.Action Changed;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EventFieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.Multiline,
            Layout.Multiline,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Trivia = TriviaKind.BlockComment
        )
    ]
    public Task Fix_terminator_comment_uses_event_baseline_and_separates_attributes() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            class C
            {
                ↓[field: System.NonSerialized] public event System.Action Changed
                        /* terminator */ ;↑
            }
            """,
            """
            class C
            {
                [field: System.NonSerialized]
                public event System.Action Changed
                /* terminator */
                ;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EventFieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.MissingWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_missing_whitespace_at_header_and_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            class C
            {
                ↓[A]public event System.Action E;↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            class C
            {
                [A] public event System.Action E;
            }
            """
        );

    [Test]
    [
        TestArea(
            typeof(EventFieldDeclarationSyntax),
            typeof(ClassDeclarationSyntax),
            AssertionKind.Fix,
            Trigger.ExcessWhitespace,
            Layout.SingleLine,
            ExpectedAction.Normalize,
            WidthPosition.NotRelevant,
            Items = ItemCount.Single
        )
    ]
    public Task Fix_excess_whitespace_at_header_and_terminator() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.VerifyAsync(
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            class C
            {
                ↓[A] 	[B(false)]  public  static  event  System.Action E  ;↑
            }
            """,
            """
            using A = System.ObsoleteAttribute;
            using B = System.CLSCompliantAttribute;

            class C
            {
                [A][B(false)] public static event System.Action E;
            }
            """
        );
}
