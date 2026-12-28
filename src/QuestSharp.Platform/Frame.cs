namespace QuestSharp.Platform;

/// <summary>What to draw now: sent to the JavaScript renderer every frame.</summary>
public sealed record Frame(string Room, IReadOnlyList<Platform> Platforms, IReadOnlyList<Sprite> Sprites, Actor Player, int Revision)
{
    public string Backdrop { get; init; } = "";
}

/// <param name="Kind">door, furniture, device or robot.</param>
/// <param name="Style">Visual variant of the object.</param>
/// <param name="State">open, searched, stopped or "".</param>
/// <param name="Progress">Search progress, 0..1.</param>
public sealed record Sprite(string Id, string Kind, string Style, double X, double Y, string State, string Label, int Facing = 1, double Progress = 0);

public sealed record Actor(double X, double Y, int Facing, bool Walking, bool Airborne);

/// <summary>Keys held during a tick.</summary>
public sealed record Input(bool Left = false, bool Right = false, bool Jump = false, bool Use = false);
