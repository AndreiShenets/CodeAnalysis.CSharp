using System.Threading.Tasks;
using AndreiShenets.CodeAnalysis.CSharp.Rules;

namespace AndreiShenets.CodeAnalysis.CSharp.Tests.Configuration;

public class DiagnosticRulesTests
{
    [Test]
    public async Task Structurally_honest_layout_has_no_help_link_without_a_rule_page()
    {
        string? helpLink = DiagnosticRules.StructurallyHonestLayout.HelpLinkUri;

        await Assert.That(helpLink).IsEmpty();
    }
}
