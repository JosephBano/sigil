using System.Collections.Immutable;
using System.Text.Json;

namespace Sigil.Rendering;

public static class BindValidator
{
    /// <summary>Reports unresolved binds in template order and, within each repeater, row order.</summary>
    public static ImmutableArray<BindValidationError> Validate(Template template, JsonElement data)
    {
        ArgumentNullException.ThrowIfNull(template);

        var errors = ImmutableArray.CreateBuilder<BindValidationError>();
        ValidateNodes(template.Nodes, new RenderContext(data), "$.nodes", errors);
        return errors.ToImmutable();
    }

    private static void ValidateNodes(
        ImmutableArray<Node> nodes,
        RenderContext context,
        string templatePath,
        ImmutableArray<BindValidationError>.Builder errors)
    {
        for (int index = 0; index < nodes.Length; index++)
        {
            string nodePath = RenderContext.AtIndex(templatePath, index);
            switch (nodes[index])
            {
                case Field field:
                    _ = TryResolve(context, field.Bind, nodePath, errors, out _, out _);
                    break;
                case Section section:
                    ValidateNodes(section.Children, context, $"{nodePath}.children", errors);
                    break;
                case Repeater repeater:
                    ValidateRepeater(repeater, context, nodePath, errors);
                    break;
            }
        }
    }

    private static void ValidateRepeater(
        Repeater repeater,
        RenderContext context,
        string nodePath,
        ImmutableArray<BindValidationError>.Builder errors)
    {
        if (!TryResolve(context, repeater.Bind, nodePath, errors, out JsonElement items, out string dataPath))
        {
            return;
        }

        if (items.ValueKind != JsonValueKind.Array)
        {
            errors.Add(new BindValidationError(repeater.Bind, dataPath, $"{nodePath}.bind", "Expected a JSON array."));
            return;
        }

        int index = 0;
        foreach (JsonElement item in items.EnumerateArray())
        {
            ValidateNodes(repeater.Children, context.ForItem(item, dataPath, index), $"{nodePath}.children", errors);
            index++;
        }
    }

    private static bool TryResolve(
        RenderContext context,
        string bind,
        string nodePath,
        ImmutableArray<BindValidationError>.Builder errors,
        out JsonElement value,
        out string dataPath)
    {
        try
        {
            value = context.Resolve(bind, out dataPath);
            return true;
        }
        catch (BindResolutionException error)
        {
            errors.Add(new BindValidationError(bind, error.Path, $"{nodePath}.bind", error.Reason));
            value = default;
            dataPath = error.Path;
            return false;
        }
    }
}
