namespace Sigil.Rendering;

/// <summary>One unresolved bind, with its data and template paths.</summary>
public sealed record BindValidationError(string Bind, string DataPath, string TemplatePath, string Reason);
