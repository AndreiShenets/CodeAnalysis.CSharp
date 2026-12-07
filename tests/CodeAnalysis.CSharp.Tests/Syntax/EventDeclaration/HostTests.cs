using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing;
using AndreiShenets.CodeAnalysis.CSharp.Tests.Testing.Metadata;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.EventDeclaration;

public class HostTests
{
    [Test]
    [
        TestArea(
            typeof(EventDeclarationSyntax),
            typeof(RecordDeclarationSyntax),
            AssertionKind.NoDiagnostic,
            Trigger.None,
            Layout.SingleLine,
            ExpectedAction.NoAction,
            WidthPosition.NotRelevant,
            Items = ItemCount.Multiple
        )
    ]
    public Task No_diagnostic_for_compact_partial_explicit_and_static_events_across_hosts() =>
        StructuralHonestyAnalyzer.VerifyAsync(
            """
            interface I
            {
                event System.Action Changed;
            }

            partial class C : I
            {
                public partial event System.Action Opened;
                public partial event System.Action Opened { add { } remove { } }
                event System.Action I.Changed { add { } remove { } }
            }

            record R
            {
                public static event System.Action Created { add { } remove { } }
            }

            struct S
            {
                [method: System.Obsolete]
                public event System.Action Moved { add { } remove { } }
            }
            """
        );
}
