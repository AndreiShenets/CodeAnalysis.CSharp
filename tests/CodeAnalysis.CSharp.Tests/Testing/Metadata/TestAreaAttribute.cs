using System;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

public enum AssertionKind { Unspecified, NoDiagnostic, Fix, Diagnostic, DirectOperation }
public enum Trigger { Unspecified, None, Multiline, OverWidth, ChildExpansion }
public enum Layout { Unspecified, SingleLine, Multiline }
public enum ExpectedAction { Unspecified, NoAction, Normalize, Expand }
public enum WidthPosition { Unspecified, NotRelevant, Below, At, Above }
public enum ItemCount { Unspecified, Empty, Single, Multiple }
public enum Indentation { Space, Tab }
public enum LineEnding { Infer, Lf, CrLf, Cr }

// API-only scaffold for human review of issue #257 tests; no validation is implemented.
[AttributeUsage(AttributeTargets.Method)]
public sealed class TestAreaAttribute(
    Type subject,
    Type host,
    AssertionKind assertion,
    Trigger trigger,
    Layout initialLayout,
    ExpectedAction action,
    WidthPosition widthPosition
) : Attribute
{
    public Type Subject { get; } = subject;
    public Type Host { get; } = host;
    public AssertionKind Assertion { get; } = assertion;
    public Trigger Trigger { get; } = trigger;
    public Layout InitialLayout { get; } = initialLayout;
    public ExpectedAction Action { get; } = action;
    public WidthPosition WidthPosition { get; } = widthPosition;
    public ItemCount Items { get; set; }
    public uint MaxLineLength { get; set; } = FormattingOptions.DefaultMaxLineLength;
    public Indentation IndentStyle { get; set; } = (Indentation)FormattingOptions.DefaultIndentStyle;
    public uint IndentSize { get; set; } = FormattingOptions.DefaultIndentSize;
    public LineEnding EndOfLine { get; set; } = LineEnding.Infer;

    public bool IsValid() =>
        throw new NotImplementedException("Pending human review of issue #257 tests.");

    public object GetIdentity() =>
        throw new NotImplementedException("Pending human review of issue #257 tests.");

    internal void ValidateAgainst(FormattingOptions actual, AssertionKind assertion, string testName) =>
        throw new NotImplementedException("Pending human review of issue #257 tests.");
}
