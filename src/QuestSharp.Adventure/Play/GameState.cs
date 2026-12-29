namespace QuestSharp.Adventure.Play;

/// <summary>Everything that changes while playing. Plain data: serialisable and cheap to clone.</summary>
public sealed class GameState
{
    private readonly SharedState shared;

    public GameState() : this(new SharedState()) { }
    public GameState(SharedState shared) => this.shared = shared;

    public string RoomId { get; set; } = "";
    public string PreviousRoomId { get; set; } = "";
    public List<string> Inventory => shared.Inventory;
    public Dictionary<string, List<string>> RoomContents { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Flags => shared.Flags;
    public int Moves { get; set; }
    public bool Ended { get; set; }
    public bool Won { get; set; }

    public List<string> ContentsOf(string room) =>
        RoomContents.TryGetValue(room, out var l) ? l : RoomContents[room] = [];

    /// <summary>Removes an entity from wherever it is (inventory or any room).</summary>
    public void Detach(string id)
    {
        Inventory.RemoveAll(i => i.Equals(id, StringComparison.OrdinalIgnoreCase));
        foreach (var l in RoomContents.Values) l.RemoveAll(i => i.Equals(id, StringComparison.OrdinalIgnoreCase));
    }

    public bool Has(string id) => Inventory.Contains(id, StringComparer.OrdinalIgnoreCase);
    public bool InRoom(string id) => ContentsOf(RoomId).Contains(id, StringComparer.OrdinalIgnoreCase);
}

/// <summary>The part of a saved game that belongs to the scene rooms. Plain data.</summary>
public sealed class SceneSave
{
    public string RoomId { get; set; } = "";
    public string PreviousRoomId { get; set; } = "";
    public string? Departure { get; set; }
    public Dictionary<string, List<string>> RoomContents { get; set; } = [];
    public int Moves { get; set; }
    public bool Ended { get; set; }
    public bool Won { get; set; }
}

/// <summary>Where to start a session: the default is the story's start room with an empty inventory.</summary>
public sealed record GameStartOptions
{
    public string? Room { get; init; }
    public IReadOnlyList<string> Inventory { get; init; } = [];
    public IReadOnlyList<string> Flags { get; init; } = [];
    /// <summary>When false the story's intro text is not emitted (useful when testing a single room).</summary>
    public bool ShowIntro { get; init; } = true;
    /// <summary>Language of the texts the player reads and types: "en" (default), a built-in code ("it") or any code with a <c>lang/{code}.bas</c> file in the story.</summary>
    public string Language { get; init; } = "en";
    /// <summary>Inventory and flags to share with rooms played by another engine; null: the session has its own.</summary>
    public SharedState? Shared { get; init; }
    /// <summary>Rooms of the game that the story does not declare: going there sets <c>GameSession.Departure</c>.</summary>
    public IReadOnlyCollection<string> ExternalRooms { get; init; } = [];
    /// <summary>Run <c>OnStart</c> but put the player nowhere: they begin in an external room.</summary>
    public bool Nowhere { get; init; }
    /// <summary>More translations (English text: translation), added before the first line is told.</summary>
    public IReadOnlyDictionary<string, string>? Texts { get; init; }
}
