using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp.Testing;
using Microsoft.CodeAnalysis.Testing;

namespace CodeAnalysis.CSharp.Tests;


public class StructuralHonestyTests
{
    [Test]
    public async Task Reports_diagnostic_and_fixes_multiline_simple_assignment_on_anchor_line()
    {
        //CSharpAnalyzerVerifier<StructurallyHonestLayoutAnalyzer, DefaultVerifier>
        CSharpCodeFixVerifier
    }
}
