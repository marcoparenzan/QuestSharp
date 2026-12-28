using QuestSharp.Adventure.Play;

namespace QuestSharp.Web;

/// <summary>A VGA or EGA frame ready for the canvas: palette indices and palette. The server computes it.</summary>
public sealed record IndexedFrame(int Mode, int Width, int Height, byte[] Indices, byte[] Palette, int CycleStart, int CycleLength, int CycleMs);

/// <summary>Asks for the retro drawing of a scene (<c>vga</c> or <c>ega</c>); null when it cannot be made.</summary>
public delegate Task<IndexedFrame?> RetroRender(SceneSnapshot scene, string look);
