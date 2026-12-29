namespace QuestSharp.Platform;

/// <summary>The part of a saved game that belongs to the platform rooms. Plain data.</summary>
public sealed class PlatformSave
{
    /// <summary>The room the player is, or was last, in; null if they never entered a platform room.</summary>
    public string? RoomId { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    /// <summary>Vertical speed, for a game saved in the middle of a jump.</summary>
    public double Vy { get; set; }
    public bool Grounded { get; set; } = true;
    public int Facing { get; set; } = 1;
    /// <summary>Every room visited so far.</summary>
    public Dictionary<string, RoomSave> Rooms { get; set; } = [];
    public bool Won { get; set; }
    public double PlayTime { get; set; }
    public int Caught { get; set; }
}

public sealed class RoomSave
{
    public Dictionary<string, RobotState> Robots { get; set; } = [];
    public List<string> Searched { get; set; } = [];
    public Dictionary<string, bool> Doors { get; set; } = [];
}
