using System.Collections.Immutable;
using System.Text.Json;

namespace Sigil.Rendering;

public static class TemplateParser
{
    public static Template Parse(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        try
        {
            using var document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            RequireObject(root, "$");
            CheckProperties(root, "$", "nodes");

            return new Template(ParseNodes(root, "nodes", "$", inRepeater: false));
        }
        catch (JsonException exception)
        {
            throw new TemplateValidationException("$", "Malformed or excessively nested JSON.", exception);
        }
    }

    private static ImmutableArray<Node> ParseNodes(
        JsonElement parent, string name, string path, bool inRepeater)
    {
        string arrayPath = $"{path}.{name}";
        JsonElement array = RequireArray(parent, name, arrayPath);
        var nodes = ImmutableArray.CreateBuilder<Node>();
        foreach (JsonElement node in array.EnumerateArray())
        {
            nodes.Add(ParseNode(node, $"{arrayPath}[{nodes.Count}]", inRepeater));
        }

        return nodes.ToImmutable();
    }

    private static Node ParseNode(JsonElement node, string path, bool inRepeater)
    {
        RequireObject(node, path);
        string type = ReadString(node, "type", path);
        string[] properties = type switch
        {
            "header" or "paragraph" => ["content"],
            "field" => ["bind"],
            "section" => ["title", "children"],
            "repeater" => ["bind", "children"],
            "signatureBlock" => ["labels"],
            _ => throw new TemplateValidationException($"{path}.type", $"Unsupported node type '{type}'."),
        };

        CheckProperties(node, path, ["type", "styleRef", .. properties]);
        string? styleRef = ReadOptionalString(node, "styleRef", path);

        return type switch
        {
            "header" => new Header(ReadString(node, "content", path), styleRef),
            "paragraph" => new Paragraph(ReadString(node, "content", path), styleRef),
            "field" => new Field(ReadBind(node, path, inRepeater), styleRef),
            "section" => new Section(
                ReadOptionalString(node, "title", path),
                ParseNodes(node, "children", path, inRepeater),
                styleRef),
            "repeater" => new Repeater(
                ReadBind(node, path, inRepeater),
                ParseNodes(node, "children", path, inRepeater: true),
                styleRef),
            _ => new SignatureBlock(ReadLabels(node, path), styleRef),
        };
    }

    private static string ReadBind(JsonElement node, string path, bool inRepeater)
    {
        string bind = ReadString(node, "bind", path);
        string[] segments = bind.Split('.');
        if (segments.Any(segment => segment.Length == 0 || segment.Any(char.IsWhiteSpace)))
        {
            throw new TemplateValidationException($"{path}.bind", "Expected a dot-separated bind without empty segments or whitespace.");
        }

        if (segments[0] == "item" && (!inRepeater || segments.Length < 2))
        {
            throw new TemplateValidationException($"{path}.bind", "An item bind must name a property inside a repeater.");
        }

        return bind;
    }

    private static ImmutableArray<string> ReadLabels(JsonElement node, string path)
    {
        string labelsPath = $"{path}.labels";
        JsonElement array = RequireArray(node, "labels", labelsPath);
        var labels = ImmutableArray.CreateBuilder<string>();
        foreach (JsonElement label in array.EnumerateArray())
        {
            labels.Add(RequireString(label, $"{labelsPath}[{labels.Count}]"));
        }

        if (labels.Count == 0)
        {
            throw new TemplateValidationException(labelsPath, "Expected at least one signature label.");
        }

        return labels.ToImmutable();
    }

    private static void RequireObject(JsonElement value, string path)
    {
        if (value.ValueKind != JsonValueKind.Object)
        {
            throw new TemplateValidationException(path, "Expected a JSON object.");
        }
    }

    private static JsonElement RequireArray(JsonElement parent, string name, string path)
    {
        if (!parent.TryGetProperty(name, out JsonElement array) || array.ValueKind != JsonValueKind.Array)
        {
            throw new TemplateValidationException(path, "Expected a JSON array.");
        }

        return array;
    }

    private static string ReadString(JsonElement parent, string name, string path)
    {
        _ = parent.TryGetProperty(name, out JsonElement value);
        return RequireString(value, $"{path}.{name}");
    }

    private static string? ReadOptionalString(JsonElement parent, string name, string path) =>
        parent.TryGetProperty(name, out JsonElement value) ? RequireString(value, $"{path}.{name}") : null;

    private static string RequireString(JsonElement value, string path)
    {
        string? result = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        if (string.IsNullOrWhiteSpace(result))
        {
            throw new TemplateValidationException(path, "Expected a non-empty string.");
        }

        return result;
    }

    private static void CheckProperties(JsonElement value, string path, params string[] allowed)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (JsonProperty property in value.EnumerateObject())
        {
            if (!seen.Add(property.Name))
            {
                throw new TemplateValidationException($"{path}.{property.Name}", "Duplicate property.");
            }

            if (!allowed.Contains(property.Name, StringComparer.Ordinal))
            {
                throw new TemplateValidationException($"{path}.{property.Name}", "Unknown property.");
            }
        }
    }
}
