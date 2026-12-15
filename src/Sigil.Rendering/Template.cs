using System.Collections.Immutable;

namespace Sigil.Rendering;

public sealed record Template(ImmutableArray<Node> Nodes);

public abstract record Node(string? StyleRef);

public sealed record Header(string Content, string? StyleRef) : Node(StyleRef);

public sealed record Paragraph(string Content, string? StyleRef) : Node(StyleRef);

public sealed record Field(string Bind, string? StyleRef) : Node(StyleRef);

public sealed record Section(string? Title, ImmutableArray<Node> Children, string? StyleRef)
    : Node(StyleRef);

public sealed record Repeater(string Bind, ImmutableArray<Node> Children, string? StyleRef)
    : Node(StyleRef);

public sealed record SignatureBlock(ImmutableArray<string> Labels, string? StyleRef)
    : Node(StyleRef);
