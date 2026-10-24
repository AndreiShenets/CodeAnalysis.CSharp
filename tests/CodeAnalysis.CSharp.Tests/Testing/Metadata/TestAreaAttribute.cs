using System;
using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

public enum AssertionKind { Unspecified, NoDiagnostic, Fix, Diagnostic, DirectOperation }
public enum Trigger { Unspecified, None, Multiline, OverWidth, ChildExpansion }
public enum Layout { Unspecified, SingleLine, Multiline }
public enum ExpectedAction { Unspecified, NoAction, Normalize, Expand }
public enum WidthPosition { Unspecified, NotRelevant, Below, At, Above }
public enum ItemCount { Unspecified, Empty, Single, Multiple }
public enum Indentation { Space, Tab }
public enum LineEnding { Infer, Lf, CrLf, Cr }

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
        Subject is not null
        && typeof(SyntaxNode).IsAssignableFrom(Subject)
        && Host is not null
        && typeof(SyntaxNode).IsAssignableFrom(Host)
        && Enum.IsDefined(Assertion)
        && Assertion != AssertionKind.Unspecified
        && Enum.IsDefined(Trigger)
        && Trigger != Trigger.Unspecified
        && Enum.IsDefined(InitialLayout)
        && InitialLayout != Layout.Unspecified
        && Enum.IsDefined(Action)
        && Action != ExpectedAction.Unspecified
        && Enum.IsDefined(WidthPosition)
        && WidthPosition != WidthPosition.Unspecified
        && Enum.IsDefined(Items)
        && Enum.IsDefined(IndentStyle)
        && Enum.IsDefined(EndOfLine)
        && MaxLineLength > 0
        && IndentSize > 0;

    public object GetIdentity()
    {
        if (!IsValid())
        {
            throw new InvalidOperationException("Cannot create an identity from invalid TestArea metadata.");
        }

        return (
            Subject,
            Host,
            Assertion,
            Trigger,
            InitialLayout,
            Action,
            WidthPosition,
            Items,
            MaxLineLength,
            IndentStyle,
            IndentSize,
            EndOfLine
        );
    }

    internal void ValidateAgainst(FormattingOptions actual, AssertionKind assertion, string testName)
    {
        if (!IsValid())
        {
            throw new InvalidOperationException($"Test '{testName}' has invalid TestArea metadata.");
        }

        ValidateValue(testName, nameof(Assertion), Assertion, assertion);
        ValidateValue(testName, nameof(MaxLineLength), MaxLineLength, actual.MaxLineLength);
        ValidateValue(testName, nameof(IndentStyle), IndentStyle, (Indentation)actual.IndentStyle);
        ValidateValue(testName, nameof(IndentSize), IndentSize, actual.IndentSize);

        string? declaredLineEnding =
            EndOfLine switch
            {
                LineEnding.Infer => null,
                LineEnding.Lf => "lf",
                LineEnding.CrLf => "crlf",
                LineEnding.Cr => "cr",
                _ => throw new InvalidOperationException($"Test '{testName}' has invalid {nameof(EndOfLine)} metadata.")
            };

        ValidateValue(testName, nameof(EndOfLine), declaredLineEnding, actual.LineEnding);
    }

    private static void ValidateValue<T>(string testName, string property, T declared, T actual)
    {
        if (!EqualityComparer<T>.Default.Equals(declared, actual))
        {
            throw new InvalidOperationException(
                $"Test '{testName}' has mismatched {property}: declared {DescribeValue(declared)}, actual {DescribeValue(actual)}."
            );
        }
    }

    private static string DescribeValue<T>(T value) =>
        value switch
        {
            null => "null",
            string text => $"\"{text.Replace("\r", "\\r").Replace("\n", "\\n")}\"",
            _ => value.ToString() ?? string.Empty
        };
}
