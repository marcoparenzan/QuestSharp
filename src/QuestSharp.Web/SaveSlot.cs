using QuestSharp.Runtime;

namespace QuestSharp.Web;

/// <summary>What one slot holds in the browser: the game and the programs written on its terminals.</summary>
public sealed class SaveSlot
{
    public const string Automatic = "auto";
    public static readonly IReadOnlyList<string> Manual = ["1", "2", "3"];

    public DateTimeOffset SavedAt { get; set; }
    /// <summary>Name of the room, to tell the slots apart.</summary>
    public string Room { get; set; } = "";
    public GameSave Game { get; set; } = new();
    public Dictionary<string, string> Programs { get; set; } = [];
}
