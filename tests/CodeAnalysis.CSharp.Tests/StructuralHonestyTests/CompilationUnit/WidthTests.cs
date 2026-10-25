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
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.Above,
        MaxLineLength = 90,
        Items = ItemCount.Multiple
    )]
    public Task Fix_required_attribute_separation_relieves_width_without_expanding_interiors() =>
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
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.ChildExpansion,
        Layout.SingleLine,
        ExpectedAction.Expand,
        WidthPosition.Above,
        MaxLineLength = 36
    )]
    public Task Fix_required_root_placement_composes_overwidth_attribute_child() =>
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
        typeof(AttributeListSyntax),
        typeof(CompilationUnitSyntax),
        AssertionKind.Fix,
        Trigger.None,
        Layout.SingleLine,
        ExpectedAction.Normalize,
        WidthPosition.At,
        MaxLineLength = 37
    )]
    public Task Fix_root_separation_precedes_attribute_width_decision() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithMaxLineLength(37)
            .VerifyAsync(
                """
                ↓using System; [assembly: System.CLSCompliant(true)] class A { } class B { }↑
                """,
                """
                using System;

                [assembly: System.CLSCompliant(true)]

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
        WidthPosition.Above,
        MaxLineLength = 20,
        Items = ItemCount.Multiple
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
        MaxLineLength = 20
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
