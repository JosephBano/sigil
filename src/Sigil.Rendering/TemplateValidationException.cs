namespace Sigil.Rendering;

public sealed class TemplateValidationException : Exception
{
    internal TemplateValidationException(string path, string reason, Exception? innerException = null)
        : base($"{path}: {reason}", innerException)
    {
        Path = path;
    }

    public string Path { get; }
}
