namespace QuestSharp.UI.Services;

/// <summary>
/// The look of the scenes: <c>hd</c> (the game's images drawn in the browser), <c>vga</c> (256 colours, mode 13) or
/// <c>ega</c> (16 colours, mode 7). The two retro looks are drawn on the server by a Screen9 card.
/// </summary>
public static class Graphics
{
    public const string Hd = "hd", Vga = "vga", Ega = "ega";
    public static readonly string[] All = [Hd, Vga, Ega];

    /// <summary>Normalises a user supplied value; anything unknown means HD.</summary>
    public static string Normalize(string? value) => value?.Trim().ToLowerInvariant() switch { Vga => Vga, Ega => Ega, _ => Hd };

    public static string Label(string g) => g switch { Vga => "VGA 256 colours", Ega => "EGA 16 colours", _ => "HD" };
}
