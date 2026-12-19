using System.Globalization;
using System.Text.Json;

namespace Sigil.Rendering;

internal readonly record struct RenderContext(
    JsonElement Data, JsonElement Item = default, string? ItemPath = null)
{
    internal JsonElement Resolve(string bind, out string path)
    {
        string[] segments = bind.Split('.');
        bool itemScoped = segments[0] == "item";
        int first = itemScoped ? 1 : 0;
        path = itemScoped ? ItemPath ?? "$" : "$";
        for (int index = first; index < segments.Length; index++)
        {
            string segment = segments[index];
            path += IsIdentifier(segment) ? $".{segment}" : $"[{JsonSerializer.Serialize(segment)}]";
        }

        if (itemScoped && ItemPath is null)
        {
            throw new BindResolutionException(path, "An item bind requires a repeater row.");
        }

        JsonElement value = itemScoped ? Item : Data;
        for (int index = first; index < segments.Length; index++)
        {
            if (value.ValueKind == JsonValueKind.Null)
            {
                throw new BindResolutionException(path, "A parent value is null.");
            }

            if (value.ValueKind != JsonValueKind.Object)
            {
                throw new BindResolutionException(path, "A parent value must be a JSON object.");
            }

            string segment = segments[index];
            if (!value.TryGetProperty(segment, out JsonElement property))
            {
                throw new BindResolutionException(path, $"Property '{segment}' is missing.");
            }

            value = property;
        }

        if (value.ValueKind == JsonValueKind.Null)
        {
            throw new BindResolutionException(path, "The value is null.");
        }

        return value;
    }

    internal RenderContext ForItem(JsonElement item, string path, int index) =>
        new(Data, item, AtIndex(path, index));

    internal static string AtIndex(string path, int index) =>
        $"{path}[{index.ToString(CultureInfo.InvariantCulture)}]";

    private static bool IsIdentifier(string segment) =>
        segment.Length > 0
        && (char.IsLetter(segment[0]) || segment[0] == '_')
        && segment.All(character => char.IsLetterOrDigit(character) || character == '_');
}
