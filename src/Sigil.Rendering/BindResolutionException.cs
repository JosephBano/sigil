namespace Sigil.Rendering;

public sealed class BindResolutionException : Exception
{
    internal BindResolutionException(string path, string reason)
        : base($"{path}: {reason}")
    {
        Path = path;
        Reason = reason;
    }

    public string Path { get; }

    public string Reason { get; }
}
