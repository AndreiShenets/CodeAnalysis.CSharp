using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.CompilationUnit;

public class WidthTests
{
    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 90,
        Entry = typeof(AttributeListSyntax),
        Items = ItemCount.Multiple,
        Boundaries = Boundary.BetweenSections | Boundary.AttributeSequence
    )]
    public Task Fix_width_splits_whole_attribute_sequence_without_expanding_fitting_interiors() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(90)
            .VerifyAsync(
                """
                ↓using System; [assembly: CLSCompliant(false)][assembly: System.Reflection.AssemblyTitle("Example")][module: System.Security.UnverifiableCode] class C { }↑
                """,
                """
                using System;
                [assembly: CLSCompliant(false)]
                [assembly: System.Reflection.AssemblyTitle("Example")]
                [module: System.Security.UnverifiableCode]
                class C { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Below,
        MaxLineLength = 50,
        Entry = typeof(AttributeListSyntax),
        Boundaries = Boundary.BetweenSections | Boundary.AttributeSequence
    )]
    public Task Fix_root_separation_leaves_attribute_line_one_below_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(50)
            .VerifyAsync(
                """
                    ↓using System; [assembly: System.CLSCompliant(true)] class A { }↑
                """,
                """
                using System;
                [assembly: System.CLSCompliant(true)] class A { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.OverWidth,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 48,
        Entry = typeof(AttributeListSyntax),
        Boundaries = Boundary.BetweenSections | Boundary.AttributeSequence
    )]
    public Task Fix_root_separation_then_attribute_line_one_above_limit() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(48)
            .VerifyAsync(
                """
                    ↓using System; [assembly: System.CLSCompliant(true)] class A { }↑
                """,
                """
                using System;
                [assembly: System.CLSCompliant(true)]
                class A { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 36,
        Entry = typeof(AttributeListSyntax),
        Boundaries = Boundary.BetweenSections | Boundary.AttributeSequence | Boundary.ChildInterior
    )]
    public Task Fix_root_placement_then_child_induced_attribute_sequence_split() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(36)
            .VerifyAsync(
                """
                ↓using System; [assembly: System.CLSCompliant(true)] class A { } class B { }↑
                """,
                """
                using System;
                [assembly:
                    System.CLSCompliant(true)
                ]
                class A { }
                class B { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.At,
        MaxLineLength = 49,
        Entry = typeof(AttributeListSyntax),
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections | Boundary.AttributeSequence
    )]
    public Task Fix_root_separation_precedes_attribute_width_decision() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(49)
            .VerifyAsync(
                """
                ↓using System; [assembly: System.CLSCompliant(true)] class A { } class B { }↑
                """,
                """
                using System;
                [assembly: System.CLSCompliant(true)] class A { }
                class B { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Multiple,
        Boundaries = Boundary.BetweenEntries | Boundary.BetweenSections
    )]
    public Task Fix_short_and_overlong_root_entries_without_width_fallback() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                ↓using System; using System.Collections.Generic; class C { } class UnavoidablyOverlongClassName { }↑
                """,
                """
                using System;
                using System.Collections.Generic;
                class C { }
                class UnavoidablyOverlongClassName { }
                """
            );

    [Test]
    [TestArea(
        typeof(CompilationUnitSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.NoDiagnostic,
        Trigger.OverWidth,
        Layout.Multiline,
        ExpectedAction.NoAction,
        WidthPosition.Above,
        MaxLineLength = 20,
        Boundaries = Boundary.BetweenSections
    )]
    public Task No_diagnostic_for_exhausted_root_width() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithMaxLineLength(20)
            .VerifyAsync(
                """
                using System.Collections.Generic;
                class UnavoidablyOverlongClassName { }
                """
            );
}
