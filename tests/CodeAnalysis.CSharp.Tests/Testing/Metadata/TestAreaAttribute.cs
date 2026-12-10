using System;
using System.Collections.Generic;
using AndreiShenets.CodeAnalysis.CSharp.Configuration;
using Microsoft.CodeAnalysis;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;

public enum AssertionKind
{
    Unspecified,
    NoDiagnostic,
    Fix,
    Diagnostic
}

public enum Trigger
{
    Unspecified,
    None,
    Multiline,
    JoinableBreak,
    OverWidth,
    ChildExpansion,
    LineEndingMismatch,
    CompactExpansionThreshold,
    EntryCount,
    MissingWhitespace,
    ExcessWhitespace
}

public enum Layout
{
    Unspecified,
    SingleLine,
    Multiline
}

public enum ExpectedAction
{
    Unspecified,
    NoAction,
    Normalize,
    Expand
}

public enum WidthPosition
{
    Unspecified,
    NotRelevant,
    Below,
    At,
    Above
}

#pragma warning disable CA1720 // 'Single' denotes item cardinality, not System.Single

public enum ItemCount
{
    Unspecified,
    Empty,
    Single,
    Multiple
}

#pragma warning restore CA1720

public enum Indentation { Space, Tab }

public enum LineEnding
{
    Infer,
    Lf,
    CrLf,
    Cr
}

[Flags]
public enum TriviaKind
{
    None = 0,
    LineComment = 1,
    BlockComment = 2,
    MultilineComment = 4,
    Documentation = 8,
    Directive = 16,
    DisabledText = 32,
    Literal = 64
}

public enum Gap
{
    Unspecified,
    NoBlankLines,
    SingleBlankLine,
    MultipleBlankLines,
    WhitespaceOnlyLines
}

public enum InputLineEnding
{
    Unspecified,
    None,
    Lf,
    CrLf,
    Cr,
    Mixed
}

public enum FinalNewline
{
    Unspecified,
    Absent,
    Present
}

public enum ConditionalBranch
{
    Unspecified,
    First,
    Alternative
}

public enum SettingsInput
{
    Default,
    InvalidEndOfLine,
    InvalidIndentStyle,
    InvalidNumeric
}

[AttributeUsage(AttributeTargets.Method)]
public sealed class TestAreaAttribute(
    Type subject,
    Type host,
    AssertionKind assertion,
    Trigger trigger,
    Layout initialLayout,
    ExpectedAction action,
    WidthPosition widthPosition
)
    : Attribute
{
    private const TriviaKind KnownTrivia =
        TriviaKind.LineComment
        | TriviaKind.BlockComment
        | TriviaKind.MultilineComment
        | TriviaKind.Documentation
        | TriviaKind.Directive
        | TriviaKind.DisabledText
        | TriviaKind.Literal;

    /// <summary>
    /// Identifies the syntax whose layout or preservation is the test's main claim, not the extension being called.
    /// For example, placing root using directives has subject <c>UsingDirectiveSyntax</c>;
    /// preserving whole-file EOF trivia has subject <c>CompilationUnitSyntax</c>.
    /// </summary>
    public Type Subject { get; } = subject;

    /// <summary>
    /// Identifies the syntax context containing the subject in the tested scenario.
    /// For root entry placement this is <c>CompilationUnitSyntax</c>, while the subject is the entry's syntax type.
    /// Whole-root scenarios use <c>CompilationUnitSyntax</c> for both subject and host because the root has no enclosing syntax.
    /// </summary>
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
    public bool DotnetFormatCompatibility { get; set; } = FormattingOptions.DefaultDotnetFormatCompatibility;
    public TriviaKind Trivia { get; set; }
    public Gap Gaps { get; set; }
    // Only for justified behavioral variants not represented by the typed dimensions.
    public string? ExplicitUniqueAttribute { get; set; }
    public InputLineEnding InputEndOfLine { get; set; }
    public FinalNewline FinalNewline { get; set; }
    public ConditionalBranch Branch { get; set; }
    public SettingsInput Settings { get; set; }

    public bool IsValid() =>
        typeof(SyntaxNode).IsAssignableFrom(Subject)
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
        && (Trivia & ~KnownTrivia) == 0
        && Enum.IsDefined(Gaps)
        && Enum.IsDefined(InputEndOfLine)
        && Enum.IsDefined(FinalNewline)
        && Enum.IsDefined(Branch)
        && Enum.IsDefined(Settings)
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
            EndOfLine,
            DotnetFormatCompatibility,
            Trivia,
            Gaps,
            ExplicitUniqueAttribute,
            InputEndOfLine,
            FinalNewline,
            Branch,
            Settings
        );
    }

    internal void ValidateAgainst(FormattingOptions actual, AssertionKind assertion, string testName)
    {
        if (!IsValid())
        {
            throw new InvalidOperationException($"Test '{testName}' has invalid TestArea metadata.");
        }

        ValidateValue(
            testName,
            nameof(Assertion),
            Assertion,
            assertion
        );

        ValidateValue(
            testName,
            nameof(MaxLineLength),
            MaxLineLength,
            actual.MaxLineLength
        );

        ValidateValue(
            testName,
            nameof(IndentStyle),
            IndentStyle,
            (Indentation)actual.IndentStyle
        );

        ValidateValue(
            testName,
            nameof(IndentSize),
            IndentSize,
            actual.IndentSize
        );

        EndOfLine declaredLineEnding =
            EndOfLine switch
            {
                LineEnding.Infer => CSharp.Configuration.EndOfLine.Infer,
                LineEnding.Lf => CSharp.Configuration.EndOfLine.Lf,
                LineEnding.CrLf => CSharp.Configuration.EndOfLine.CrLf,
                LineEnding.Cr => CSharp.Configuration.EndOfLine.Cr,
                _ => throw new InvalidOperationException($"Test '{testName}' has invalid {nameof(EndOfLine)} metadata.")
            };

        ValidateValue(
            testName,
            nameof(EndOfLine),
            declaredLineEnding,
            actual.LineEnding
        );

        ValidateValue(
            testName,
            nameof(DotnetFormatCompatibility),
            DotnetFormatCompatibility,
            actual.DotnetFormatCompatibility
        );
    }

    private static void ValidateValue<TValue>(string testName, string property, TValue declared, TValue actual)
    {
        if (!EqualityComparer<TValue>.Default.Equals(declared, actual))
        {
            throw new InvalidOperationException(
                $"Test '{testName}' has mismatched {property}: declared {
                    DescribeValue(declared)
                }, actual {DescribeValue(actual)}."
            );
        }
    }

    private static string DescribeValue<TValue>(TValue value) =>
        value switch
        {
            null => "null",
            string text => $"\"{text.Replace("\r", "\\r").Replace("\n", "\\n")}\"",
            _ => value.ToString() ?? string.Empty
        };
}
