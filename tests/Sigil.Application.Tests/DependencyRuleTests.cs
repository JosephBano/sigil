using System.Reflection;

namespace Sigil.Application.Tests;

/// <summary>
/// Guards Article I.1 of the CONSTITUTION: dependencies point inward.
/// <c>Sigil.Domain</c> knows nobody; <c>Sigil.Application</c> knows <c>Sigil.Domain</c> only.
/// <para>
/// Enforced here rather than in a reviewer checklist, because the violation that matters
/// is the accidental one.
/// </para>
/// </summary>
public class DependencyRuleTests
{
    private static IEnumerable<string> ReferencesOf(string assemblyName) =>
        Assembly.Load(assemblyName).GetReferencedAssemblies().Select(reference => reference.Name!);

    [Fact]
    public void Domain_references_no_other_sigil_assembly()
    {
        Assert.Empty(ReferencesOf("Sigil.Domain")
            .Where(name => name.StartsWith("Sigil.", StringComparison.Ordinal)));
    }

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Npgsql")]
    [InlineData("QuestPDF")]
    public void Domain_references_no_infrastructure(string forbiddenPrefix)
    {
        Assert.DoesNotContain(
            ReferencesOf("Sigil.Domain"),
            name => name.StartsWith(forbiddenPrefix, StringComparison.Ordinal));
    }

    [Fact]
    public void Application_references_domain_only_among_sigil_assemblies()
    {
        string[] sigilReferences = ReferencesOf("Sigil.Application")
            .Where(name => name.StartsWith("Sigil.", StringComparison.Ordinal))
            .ToArray();

        // Sigil.Application talks to the renderer through IPdfRenderer (ADR-0005),
        // so a direct reference to Sigil.Rendering is a design error.
        Assert.DoesNotContain("Sigil.Rendering", sigilReferences);
        Assert.DoesNotContain("Sigil.Infrastructure", sigilReferences);
        Assert.DoesNotContain("Sigil.Api", sigilReferences);
    }

    [Theory]
    [InlineData("Microsoft.EntityFrameworkCore")]
    [InlineData("Microsoft.AspNetCore")]
    [InlineData("Npgsql")]
    public void Application_references_no_infrastructure(string forbiddenPrefix)
    {
        Assert.DoesNotContain(
            ReferencesOf("Sigil.Application"),
            name => name.StartsWith(forbiddenPrefix, StringComparison.Ordinal));
    }
}
