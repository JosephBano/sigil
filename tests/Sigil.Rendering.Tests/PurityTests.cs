using System.Reflection;

namespace Sigil.Rendering.Tests;

/// <summary>
/// Guards ADR-0005 and Article I.2 of the CONSTITUTION: <c>Sigil.Rendering</c> is a pure
/// library. It may depend on QuestPDF and the .NET base library, and on nothing else.
/// <para>
/// These tests exist so the rule is enforced by CI instead of by reviewer vigilance.
/// If one of them fails, the fix is to remove the dependency — never to relax the test.
/// </para>
/// </summary>
public class PurityTests
{
    private static Assembly Rendering => Assembly.Load("Sigil.Rendering");

    [Fact]
    public void Rendering_references_no_other_sigil_assembly()
    {
        string[] sigilReferences = Rendering
            .GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name.StartsWith("Sigil.", StringComparison.Ordinal))
            .ToArray();

        Assert.Empty(sigilReferences);
    }

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Microsoft.Extensions.DependencyInjection")]
    [InlineData("Microsoft.Extensions.Configuration")]
    [InlineData("Microsoft.Extensions.Hosting")]
    [InlineData("Npgsql")]
    public void Rendering_references_no_infrastructure(string forbiddenPrefix)
    {
        Assert.DoesNotContain(
            Rendering.GetReferencedAssemblies().Select(reference => reference.Name!),
            name => name.StartsWith(forbiddenPrefix, StringComparison.Ordinal));
    }
}
