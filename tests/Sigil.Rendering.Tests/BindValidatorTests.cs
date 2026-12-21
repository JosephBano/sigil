using System.Text.Json;

namespace Sigil.Rendering.Tests;

public sealed class BindValidatorTests
{
    [Fact]
    public void Inspection_example_reports_all_missing_and_null_binds_in_order()
    {
        Template template = TemplateParser.Parse(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "inspection-report.template.json")));
        using var data = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "inspection-report.incomplete-data.json")));

        Assert.Collection(BindValidator.Validate(template, data.RootElement),
            error => Assert.Equal(new BindValidationError("inspection.site", "$.inspection.site",
                "$.nodes[2].children[0].bind", "Property 'site' is missing."), error),
            error => Assert.Equal(new BindValidationError("item.description", "$.inspection.findings[1].description",
                "$.nodes[2].children[1].children[0].bind", "Property 'description' is missing."), error),
            error => Assert.Equal(new BindValidationError("item.description", "$.inspection.findings[2].description",
                "$.nodes[2].children[1].children[0].bind", "The value is null."), error));
    }

    [Fact]
    public void Nested_repeaters_use_parent_scope_then_restore_it_for_siblings()
    {
        Template template = TemplateParser.Parse("""
            { "nodes": [
              { "type": "repeater", "bind": "groups", "children": [
                { "type": "repeater", "bind": "item.rows", "children": [
                  { "type": "field", "bind": "item.name" },
                  { "type": "field", "bind": "report.title" }
                ] },
                { "type": "field", "bind": "item.groupName" }
              ] }
            ] }
            """);
        using var data = JsonDocument.Parse("""
            {
              "report": { "title": "Informe" },
              "groups": [
                { "groupName": "A", "rows": [{}, { "name": "Fila 2" }] },
                { "groupName": "B", "rows": [{ "name": "Fila 3" }] }
              ]
            }
            """);

        BindValidationError error = Assert.Single(BindValidator.Validate(template, data.RootElement));
        Assert.Equal("$.groups[0].rows[0].name", error.DataPath);
        Assert.Equal("$.nodes[0].children[0].children[0].bind", error.TemplatePath);
    }

    [Theory]
    [InlineData("{}", "Property 'rows' is missing.")]
    [InlineData("""{ "rows": null }""", "The value is null.")]
    [InlineData("""{ "rows": {} }""", "Expected a JSON array.")]
    public void Invalid_repeater_does_not_invent_row_errors_or_skip_other_fields(string json, string reason)
    {
        Template template = TemplateParser.Parse("""
            { "nodes": [
              { "type": "repeater", "bind": "rows", "children": [{ "type": "field", "bind": "item.name" }] },
              { "type": "field", "bind": "title" }
            ] }
            """);
        using var data = JsonDocument.Parse(json);

        Assert.Collection(BindValidator.Validate(template, data.RootElement),
            error => Assert.Equal(new BindValidationError("rows", "$.rows", "$.nodes[0].bind", reason), error),
            error => Assert.Equal("$.title", error.DataPath));
    }

    [Fact]
    public void Empty_repeaters_are_valid_and_values_are_not_coerced()
    {
        Template template = TemplateParser.Parse("""
            { "nodes": [
              { "type": "repeater", "bind": "rows", "children": [{ "type": "field", "bind": "item.name" }] },
              { "type": "field", "bind": "count" },
              { "type": "field", "bind": "approved" }
            ] }
            """);
        using var data = JsonDocument.Parse("""{ "rows": [], "count": 0, "approved": false }""");

        Assert.Empty(BindValidator.Validate(template, data.RootElement));
    }

    [Theory]
    [InlineData("null", "A parent value is null.")]
    [InlineData("[]", "A parent value must be a JSON object.")]
    [InlineData("42", "A parent value must be a JSON object.")]
    public void Wrong_row_shape_reports_the_concrete_data_path(string row, string reason)
    {
        Template template = TemplateParser.Parse("""
            { "nodes": [
              { "type": "repeater", "bind": "rows", "children": [{ "type": "field", "bind": "item.full-name" }] }
            ] }
            """);
        using var data = JsonDocument.Parse("{\"rows\":[" + row + "]}");

        BindValidationError error = Assert.Single(BindValidator.Validate(template, data.RootElement));
        Assert.Equal("$.rows[0][\"full-name\"]", error.DataPath);
        Assert.Equal(reason, error.Reason);
    }
}
