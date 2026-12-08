using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Text;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;

public sealed class DiagnosticMarkupParserTests
{
    [Test]
    public async Task Parses_diagnostic_ids_and_spans()
    {
        ParsedDiagnosticMarkup markup =
            DiagnosticMarkupParser.Parse(
                "class ↓TEST0001↓BadType↑ { ↓Other↑int Value; }"
            );

        await Assert.That(markup.Source)
            .IsEqualTo("class BadType { Otherint Value; }");

        ExpectedDiagnosticMarker[] diagnostics =
            markup.Diagnostics
                .OrderBy(static diagnostic => diagnostic.Order)
                .ToArray();

        await Assert.That(diagnostics.Length).IsEqualTo(2);

        await Assert.That(diagnostics[0].DiagnosticId)
            .IsEqualTo("TEST0001");

        await Assert.That(diagnostics[0].Text)
            .IsEqualTo("BadType");

        await Assert.That(diagnostics[0].Span)
            .IsEqualTo(new TextSpan(6, 7));

        await Assert.That(diagnostics[1].DiagnosticId).IsNull();

        await Assert.That(diagnostics[1].Text)
            .IsEqualTo("Other");
    }

    [Test]
    public async Task Uses_custom_markers()
    {
        ParsedDiagnosticMarkup markup =
            DiagnosticMarkupParser.Parse(
                "class [[TEST0001[[BadType]] { }",
                new DiagnosticMarkerOptions("[[", "]]")
            );

        await Assert.That(markup.Source)
            .IsEqualTo("class BadType { }");

        await Assert.That(markup.Diagnostics.Count).IsEqualTo(1);

        await Assert.That(markup.Diagnostics[0].DiagnosticId)
            .IsEqualTo("TEST0001");

        await Assert.That(markup.Diagnostics[0].Text)
            .IsEqualTo("BadType");
    }

    [Test]
    public void Throws_when_source_is_null()
    {
        Assert.Throws<ArgumentNullException>(
            "source",
            static () => DiagnosticMarkupParser.Parse(null!)
        );
    }

    [Test]
    public void Throws_when_source_is_empty()
    {
        Assert.Throws<ArgumentException>(static () => DiagnosticMarkupParser.Parse(string.Empty));
    }

    [Test]
    public async Task Throws_when_markup_contains_unexpected_end_marker()
    {
        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                static () => DiagnosticMarkupParser.Parse("class BadType↑ { }")
            );

        await Assert.That(exception.Message)
            .Contains("Unexpected end marker");
    }

    [Test]
    public async Task Throws_when_markup_without_diagnostic_id_is_missing_end_marker()
    {
        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                static () => DiagnosticMarkupParser.Parse("class ↓BadType { }")
            );

        await Assert.That(exception.Message)
            .Contains("Missing end marker");
    }

    [Test]
    public async Task Throws_when_markup_with_diagnostic_id_is_missing_end_marker()
    {
        InvalidOperationException exception =
            Assert.Throws<InvalidOperationException>(
                static () => DiagnosticMarkupParser.Parse("class ↓TEST0001↓BadType { }")
            );

        await Assert.That(exception.Message)
            .Contains("Missing end marker");
    }
}
