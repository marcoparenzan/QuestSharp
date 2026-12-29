using QuestSharp.Adventure.Play;
using QuestSharp.Platform;

namespace QuestSharp.Runtime;

/// <summary>A play-through written down: plain data, meant to be serialised (the Player keeps it as JSON).</summary>
public sealed class GameSave
{
    public const int CurrentVersion = 1;

    public int Version { get; set; } = CurrentVersion;
    /// <summary>The title in <c>game.yaml</c>, to refuse the save of another game.</summary>
    public string Game { get; set; } = "";
    public string RoomType { get; set; } = "";
    public string RoomId { get; set; } = "";
    public List<string> Inventory { get; set; } = [];
    public List<string> Flags { get; set; } = [];
    /// <summary>The last lines the player read, in the language they were told.</summary>
    public List<LogLine> Log { get; set; } = [];
    public double ElapsedSeconds { get; set; }
    /// <summary>Null when the game has no scene rooms.</summary>
    public SceneSave? Scene { get; set; }
    public PlatformSave Platform { get; set; } = new();
}
