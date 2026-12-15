namespace Sigil.Rendering.Tests;

public sealed class TemplateParserTests
{
    [Fact]
    public void Reads_the_example_template_as_an_immutable_typed_tree()
    {
        string json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "inspection-report.template.json"));
        Template template = TemplateParser.Parse(json);

        Assert.Equal("title", Assert.IsType<Header>(template.Nodes[0]).StyleRef);
        Assert.IsType<Paragraph>(template.Nodes[1]);
        var section = Assert.IsType<Section>(template.Nodes[2]);
        Assert.Equal("Resultados", section.Title);
        Assert.Equal("inspection.site", Assert.IsType<Field>(section.Children[0]).Bind);
        var repeater = Assert.IsType<Repeater>(section.Children[1]);
        Assert.Equal("inspection.findings", repeater.Bind);
        Assert.Equal("item.description", Assert.IsType<Field>(Assert.Single(repeater.Children)).Bind);
        Assert.Equal("Revisado por", Assert.IsType<SignatureBlock>(template.Nodes[3]).Labels[1]);
    }

    [Fact]
    public void Nested_repeaters_can_bind_relative_to_their_parent_item()
    {
        Template template = TemplateParser.Parse("""
            {
              "nodes": [{
                "type": "repeater",
                "bind": "groups",
                "children": [{
                  "type": "repeater",
                  "bind": "item.rows",
                  "children": [{ "type": "field", "bind": "item.name" }]
                }]
              }]
            }
            """);

        var outer = Assert.IsType<Repeater>(Assert.Single(template.Nodes));
        Assert.Equal("item.rows", Assert.IsType<Repeater>(Assert.Single(outer.Children)).Bind);
    }

    [Theory]
    [InlineData("{", "$")]
    [InlineData("[]", "$")]
    [InlineData("{}", "$.nodes")]
    [InlineData("""{"nodes":[null]}""", "$.nodes[0]")]
    [InlineData("""{"nodes":[{"type":"chart"}]}""", "$.nodes[0].type")]
    [InlineData("""{"nodes":[{"type":"header","content":null}]}""", "$.nodes[0].content")]
    [InlineData("""{"nodes":[{"type":"field","bind":"customer..name"}]}""", "$.nodes[0].bind")]
    [InlineData("""{"nodes":[{"type":"field","bind":"item.label"}]}""", "$.nodes[0].bind")]
    [InlineData("""{"nodes":[{"type":"section","children":[{"type":"field"}]}]}""", "$.nodes[0].children[0].bind")]
    [InlineData("""{"nodes":[{"type":"repeater","bind":"rows","children":[{"type":"field","bind":"item"}]}]}""", "$.nodes[0].children[0].bind")]
    [InlineData("""{"nodes":[{"type":"signatureBlock","labels":[""]}]}""", "$.nodes[0].labels[0]")]
    [InlineData("""{"nodes":[{"type":"signatureBlock","labels":[]}]}""", "$.nodes[0].labels")]
    [InlineData("""{"nodes":[{"type":"paragraph","content":"Demo","style":{}}]}""", "$.nodes[0].style")]
    [InlineData("""{"nodes":[],"nodes":[]}""", "$.nodes")]
    public void Rejects_invalid_templates_at_the_precise_path(string json, string path)
    {
        var error = Assert.Throws<TemplateValidationException>(() => TemplateParser.Parse(json));

        Assert.Equal(path, error.Path);
    }
}
