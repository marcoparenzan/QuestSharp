namespace QuestSharp.Platform;

/// <summary>
/// Fluent construction of a platform room in C#. It fills the same model that <c>room.yaml</c> does.
/// <code>
/// var room = PlatformRoomBuilder.Create("lab", "Laboratory")
///     .Platform(0, 560, 960)
///     .Spawn(60, 560)
///     .Robot("unit7", 500, 560, from: 300, to: 700)
///     .Terminal("console", 820, 560, controls: ["unit7"])
///     .Build();
/// </code>
/// </summary>
public sealed class PlatformRoomBuilder
{
    private readonly RoomDefinition room;

    private PlatformRoomBuilder(RoomDefinition room) => this.room = room;

    public static PlatformRoomBuilder Create(string id, string name) => new(new RoomDefinition { Id = id, Name = name });

    public PlatformRoomBuilder Describe(string description, string firstEnter = "")
    {
        room.Description = description; room.FirstEnter = firstEnter; return this;
    }

    public PlatformRoomBuilder Spawn(double x, double y) { room.Spawn = new() { X = x, Y = y }; return this; }

    public PlatformRoomBuilder Platform(double x, double y, double width)
    {
        room.Platforms.Add(new() { X = x, Y = y, Width = width }); return this;
    }

    public PlatformRoomBuilder Robot(string id, double x, double y, double from, double to, double speed = 90, string name = "robot") =>
        Add(room.Robots, new Robot { Id = id, Name = name, X = x, Y = y, From = from, To = to, Speed = speed });

    public PlatformRoomBuilder Furniture(string id, double x, double y, string name, string found = "", string gives = "", string kind = "cabinet") =>
        Add(room.Furniture, new Furniture { Id = id, Name = name, X = x, Y = y, Found = found, Gives = gives, Kind = kind });

    public PlatformRoomBuilder Terminal(string id, double x, double y, IEnumerable<string> controls, string requires = "", bool pausesWorld = true, string name = "terminal") =>
        Add(room.Devices, new Device { Id = id, Name = name, X = x, Y = y, Controls = [.. controls], Requires = requires, PausesWorld = pausesWorld });

    public PlatformRoomBuilder Gadget(string id, double x, double y, string kind, string name) =>
        Add(room.Devices, new Device { Id = id, Name = name, X = x, Y = y, Kind = kind });

    public PlatformRoomBuilder Door(string id, double x, double y, string to, bool open = false, int? code = null, string name = "door") =>
        Add(room.Doors, new Door { Id = id, Name = name, X = x, Y = y, To = to, Open = open, Code = code });

    public RoomDefinition Build() => room;

    private PlatformRoomBuilder Add<T>(List<T> list, T element) { list.Add(element); return this; }
}
