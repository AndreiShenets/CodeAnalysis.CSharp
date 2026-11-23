extern alias FixtureFramework;

using Timestamp = FixtureFramework::System.DateTimeOffset;
using Text = global::System.Text;

[assembly: System.Reflection.AssemblyMetadata("Fixture", "Synthetic projection layouts")]
[module: System.Runtime.CompilerServices.SkipLocalsInit]

namespace Sample.Project.Syntax
{
    namespace Labels
    {
        using Words = System.Collections.Generic.Dictionary<string, string>;

        internal delegate TResult LabelConverter<in TSource, out TResult>(TSource value, string suffix);

        internal interface ILabelSource<out T> { T GetLabel(); }

        internal abstract class LabelSource(string prefix)
        {
            protected string Prefix { get; } = prefix;
        }

        /// <summary>Keeps the display labels together with their capture time and rendering rules.</summary>
        [ProjectionMetadata("strip", Shade = "sand"), Serializable]
        internal sealed class LabelStrip(Text.StringBuilder text, Timestamp capturedAt) : LabelSource("strip"), ILabelSource<string>
        {
            public Timestamp CapturedAt { get; } = capturedAt;

            public LabelStrip(string text) : this(new Text.StringBuilder(text), Timestamp.UnixEpoch) { }

            string ILabelSource<string>.GetLabel() => $"{Prefix}:{text}";

            [return: System.Diagnostics.CodeAnalysis.NotNull]
            public string Describe([System.Diagnostics.CodeAnalysis.DisallowNull] string? suffix = "detail") =>
                text.Append(' ').Append(suffix).ToString();
        }

        internal sealed class FoldedLabel : LabelSource, ILabelSource<string>
        {
            private readonly Words _parts;

            public FoldedLabel(string left, string right) : base("fold")
            {
                _parts = new Words { { "left", left }, { "right", right } };
            }

            string ILabelSource<string>.GetLabel() =>
                new Text.StringBuilder(Prefix).Append(' ').AppendJoin(' ', _parts.Values).ToString();
        }

        [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
        internal sealed class ProjectionMetadataAttribute(string label) : Attribute
        {
            public string Label { get; } = label;
            public string Shade { get; set; } = "paper";
        }
    }
}
