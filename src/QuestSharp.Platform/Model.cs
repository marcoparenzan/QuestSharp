using System.ComponentModel;
using YamlDotNet.Serialization;

namespace QuestSharp.Platform;

// The data of a game made of playable rooms. Logic is English (ids, verbs); texts can be translated.
// Coordinates are logical pixels on a 960 x 600 screen; (x, y) is the bottom centre of a thing, i.e. where it stands.

/// <summary>The content of <c>rooms/{id}/room.yaml</c>.</summary>
public sealed class RoomDefinition
{
    public const int Width = 960, Height = 600;

    /// <summary>The folder name; not stored in the file.</summary>
    [YamlIgnore]
    public string Id { get; set; } = "";
    /// <summary>See <see cref="RoomTypes"/>; a file without it is a platform room.</summary>
    [DefaultValue(RoomTypes.Platform), YamlMember(Order = -10)] public string Type { get; set; } = RoomTypes.Platform;
    [YamlMember(Order = -9)] public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    /// <summary>Told the first time the player enters.</summary>
    public string FirstEnter { get; set; } = "";
    /// <summary>Optional key for an illustrated backdrop in the platform renderer.</summary>
    [DefaultValue("")]
    public string Backdrop { get; set; } = "";
    public Point Spawn { get; set; } = new();
    public List<Platform> Platforms { get; set; } = [];
    public List<Robot> Robots { get; set; } = [];
    public List<Furniture> Furniture { get; set; } = [];
    public List<Device> Devices { get; set; } = [];
    public List<Door> Doors { get; set; } = [];

    /// <summary>Every thing with an id, in drawing order.</summary>
    public IEnumerable<Element> Elements() => Doors.Cast<Element>().Concat(Furniture).Concat(Devices).Concat(Robots);

    public Element? Find(string id) => Elements().FirstOrDefault(e => e.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
}

public sealed class Point
{
    public double X { get; set; }
    public double Y { get; set; }
}

/// <summary>A one-way platform: the player can jump through it from below and stands on it from above.</summary>
public sealed class Platform
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; } = 200;

    public bool Covers(double x) => x >= X && x <= X + Width;
}

public abstract class Element
{
    // these come first in the file, whatever the kind of element
    [YamlMember(Order = -5)] public string Id { get; set; } = "";
    /// <summary>What the player reads and types.</summary>
    [YamlMember(Order = -4)] public string Name { get; set; } = "";
    [YamlMember(Order = -3)] public double X { get; set; }
    [YamlMember(Order = -2)] public double Y { get; set; }
    [YamlMember(Order = -1)] public string Description { get; set; } = "";
}

/// <summary>Patrols between <see cref="From"/> and <see cref="To"/>; touching it sends the player back to the spawn point.</summary>
public sealed class Robot : Element
{
    /// <summary>Look of the robot: empty (sentry), cleaner or drone.</summary>
    [DefaultValue("")]
    public string Kind { get; set; } = "";
    public double From { get; set; }
    public double To { get; set; }
    [DefaultValue(90d)] public double Speed { get; set; } = 90;
}

public sealed class Furniture : Element
{
    /// <summary>Look of the piece: cabinet, desk, shelf, sofa.</summary>
    [DefaultValue("cabinet")] public string Kind { get; set; } = "cabinet";
    /// <summary>What the player learns by searching it.</summary>
    public string Found { get; set; } = "";
    /// <summary>Item that goes into the inventory after searching, if any.</summary>
    public string Gives { get; set; } = "";
}

public sealed class Device : Element
{
    /// <summary><c>terminal</c> opens a console where the player writes programs; any other kind runs the room's <c>OnUse</c> hook.</summary>
    [DefaultValue("terminal")] public string Kind { get; set; } = "terminal";
    /// <summary>Item needed to use it, if any.</summary>
    public string Requires { get; set; } = "";
    /// <summary>Ids of the robots and doors that programs run on this terminal can reach.</summary>
    public List<string> Controls { get; set; } = [];
    /// <summary>False: the robots keep moving while the console is open.</summary>
    [DefaultValue(true)] public bool PausesWorld { get; set; } = true;
    /// <summary>Text shown in the editor when the console opens for the first time.</summary>
    public string Program { get; set; } = "";
}

public sealed class Door : Element
{
    public const string Exit = "exit";

    /// <summary>Destination room id, or <c>exit</c> to finish the game.</summary>
    public string To { get; set; } = "";
    /// <summary>Where the player appears in the destination; null means its spawn point.</summary>
    public Point? Arrive { get; set; }
    public bool Open { get; set; }
    /// <summary>When set, a program must call <c>Unlock(code)</c>; <c>Open()</c> is not enough.</summary>
    public int? Code { get; set; }
}
