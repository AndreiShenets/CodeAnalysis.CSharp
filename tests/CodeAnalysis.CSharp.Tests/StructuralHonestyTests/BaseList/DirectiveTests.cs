using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.CodeFixes;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.StructuralHonestyTests.BaseList;

[Skip("All current test classes are temporarily skipped.")]
public class DirectiveTests
{
    [Test]
    public Task Fix_colon_boundary_keeps_exact_directives_and_disabled_text_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "↓interface IFirst { }\ninterface ISecond { }\nclass C\n    :\r\n\n \t#if FIRST  // choice\r\n\n // active\n\n  #else \r  disabled\r\n\n \t#endif  \n\nIFirst, ISecond\n{ }↑",
                "interface IFirst { }\ninterface ISecond { }\nclass C\n    :\n \t#if FIRST  // choice\r\n    // active\n  #else \r  disabled\r\n\n \t#endif  \n    IFirst,\n    ISecond\n{ }"
            );

    [Test]
    public Task Fix_colon_boundary_keeps_exact_directives_and_disabled_text_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "↓interface IFirst { }\ninterface ISecond { }\nclass C\n    :\n\n \t#if FIRST  // choice\r\n  disabled\r\n \t\n  #else \r\n\n // active\n\n \t#endif  \r\n\nIFirst, ISecond\n{ }↑",
                "interface IFirst { }\r\ninterface ISecond { }\r\nclass C\n    :\r\n \t#if FIRST  // choice\r\n  disabled\r\n \t\n  #else \r\n    // active\r\n \t#endif  \r\n    IFirst,\r\n    ISecond\n{ }"
            );

    [Test]
    public Task Fix_inter_entry_boundary_removes_gaps_around_directives_with_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("cr")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "↓interface IFirst { }\ninterface ISecond { }\nstruct S : IFirst,\n\n  #if FIRST \n\n // next\r\n\n \t#else  // other\r\n disabled\r\n\n #endif \r\n\nISecond\n{ }↑",
                "interface IFirst { }\rinterface ISecond { }\rstruct S : IFirst,\r  #if FIRST \n    // next\r \t#else  // other\r\n disabled\r\n\n #endif \r\n    ISecond\n{ }"
            );

    [Test]
    public Task Fix_inter_entry_boundary_removes_gaps_around_directives_without_symbol() =>
        T<StructuralHonestyAnalyzer, StructuralHonestyFixProvider>.CreateTest()
            .WithFixIterations()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "↓interface IFirst { }\ninterface ISecond { }\nstruct S : IFirst,\r\n\n  #if FIRST \r disabled\n\n \t#else  // other\r\n\n // next\r\n\n #endif \n\nISecond\n{ }↑",
                "interface IFirst { }\ninterface ISecond { }\nstruct S : IFirst,\n  #if FIRST \r disabled\n\n \t#else  // other\r\n    // next\n #endif \n    ISecond\n{ }"
            );

    [Test]
    public Task No_diagnostic_for_directive_eols_conflicting_with_configuration_with_symbol() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("lf")
            .WithPreprocessorSymbols("FIRST")
            .VerifyAsync(
                "interface IFirst { }\ninterface ISecond { }\nclass C\n    :\n \t#if FIRST  // choice\r\n    // active\n  #else \r  disabled\r\n\n \t#endif  \n    IFirst,\n    ISecond\n{ }"
            );

    [Test]
    public Task No_diagnostic_for_directive_eols_conflicting_with_configuration_without_symbol() =>
        StructuralHonestyAnalyzer.CreateTest()
            .WithEndOfLine("crlf")
            .WithPreprocessorSymbols()
            .VerifyAsync(
                "interface IFirst { }\r\ninterface ISecond { }\r\nclass C\n    :\r\n \t#if FIRST  // choice\r\n  disabled\r\n \t\n  #else \r\n    // active\r\n \t#endif  \r\n    IFirst,\r\n    ISecond\n{ }"
            );
}
