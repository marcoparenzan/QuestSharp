namespace CyberQuest.Platform;

/// <summary>Kinds of things the designer can add to a room.</summary>
public enum PieceKind { Platform, Robot, Furniture, Terminal, Gadget, Door }

/// <summary>
/// The editing operations of the platform designer on a loaded game. A selection is a <see cref="Platform"/>, an
/// <see cref="Element"/> or the spawn <see cref="Point"/>. Things that stand snap to the platform under them.
/// </summary>
public sealed class RoomEditor(GameDefinition game)
{
    public const double Grid = 10;

    public GameDefinition Game => game;

    public static double Snap(double v) => Math.Round(v / Grid) * Grid;

    /// <summary>The height of the first platform at or below (x, y), else of the nearest one covering x.</summary>
    public static double? Ground(RoomDefinition room, double x, double y)
    {
        var under = room.Platforms.Where(p => p.Covers(x)).ToList();
        if (under.Count == 0) return null;
        return under.Where(p => p.Y >= y - 2 * Grid).Select(p => (double?)p.Y).Min() ?? under.Max(p => p.Y);   // everything is above: the lowest of them
    }

    /// <summary>What is at a point of the room, the topmost first.</summary>
    public static object? HitTest(RoomDefinition room, double x, double y)
    {
        var element = room.Elements().LastOrDefault(e => Math.Abs(x - e.X) <= 30 && y <= e.Y && y >= e.Y - 70);
        if (element is not null) return element;
        if (Math.Abs(x - room.Spawn.X) <= 16 && y <= room.Spawn.Y && y >= room.Spawn.Y - 64) return room.Spawn;
        return room.Platforms.LastOrDefault(p => p.Covers(x) && y >= p.Y - 6 && y <= p.Y + 16);
    }

    public object Add(RoomDefinition room, PieceKind kind, double x, double y)
    {
        x = Math.Clamp(Snap(x), 0, RoomDefinition.Width);
        y = Math.Clamp(Snap(y), 0, RoomDefinition.Height);
        if (kind == PieceKind.Platform)
        {
            var platform = new Platform { X = Math.Clamp(x - 100, 0, RoomDefinition.Width - 200), Y = y, Width = 200 };
            room.Platforms.Add(platform);
            return platform;
        }
        y = Ground(room, x, y) ?? y;
        Element element = kind switch
        {
            PieceKind.Robot => new Robot { Name = "robot", From = Math.Max(0, x - 100), To = Math.Min(RoomDefinition.Width, x + 100) },
            PieceKind.Furniture => new Furniture { Name = "cabinet" },
            PieceKind.Terminal => new Device { Name = "terminal" },
            PieceKind.Gadget => new Device { Name = "microwave", Kind = "microwave" },
            _ => new Door { Name = "door", To = game.Rooms.Keys.FirstOrDefault(id => id != room.Id) ?? Door.Exit },
        };
        (element.X, element.Y, element.Id) = (x, y, FreeId(room, element.Name));
        switch (element)
        {
            case Robot r: room.Robots.Add(r); break;
            case Furniture f: room.Furniture.Add(f); break;
            case Device d: room.Devices.Add(d); break;
            case Door d: room.Doors.Add(d); break;
        }
        return element;
    }

    private static string FreeId(RoomDefinition room, string name)
    {
        var i = 1;
        while (room.Find($"{name}{i}") is not null) i++;
        return $"{name}{i}";
    }

    /// <summary>Moves a selection to (x, y). A platform takes along what stands on it; a robot takes its patrol.</summary>
    public void Move(RoomDefinition room, object selection, double x, double y)
    {
        x = Math.Clamp(Snap(x), 0, RoomDefinition.Width);
        y = Math.Clamp(Snap(y), 0, RoomDefinition.Height);
        switch (selection)
        {
            case Platform p:
                x = Math.Min(x, RoomDefinition.Width - p.Width);
                var (dx, dy) = (x - p.X, y - p.Y);
                bool On(double ex, double ey) => p.Covers(ex) && Math.Abs(ey - p.Y) < 0.5;
                var riders = room.Elements().Where(e => On(e.X, e.Y)).ToList();
                var spawnRides = On(room.Spawn.X, room.Spawn.Y);
                (p.X, p.Y) = (x, y);
                foreach (var e in riders) Shift(e, dx, dy);
                if (spawnRides) (room.Spawn.X, room.Spawn.Y) = (room.Spawn.X + dx, room.Spawn.Y + dy);
                break;
            case Element e:
                Shift(e, x - e.X, (Ground(room, x, y) ?? y) - e.Y);
                break;
            case Point spawn:
                (spawn.X, spawn.Y) = (x, Ground(room, x, y) ?? y);
                break;
        }
    }

    private static void Shift(Element e, double dx, double dy)
    {
        (e.X, e.Y) = (e.X + dx, e.Y + dy);
        if (e is Robot r) (r.From, r.To) = (r.From + dx, r.To + dx);
    }

    public void Delete(RoomDefinition room, object selection)
    {
        switch (selection)
        {
            case Platform p: room.Platforms.Remove(p); return;
            case Robot r: room.Robots.Remove(r); break;
            case Furniture f: room.Furniture.Remove(f); break;
            case Device d: room.Devices.Remove(d); break;
            case Door d: room.Doors.Remove(d); break;
            default: return;
        }
        foreach (var device in room.Devices)
            device.Controls.RemoveAll(id => id.Equals(((Element)selection).Id, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>A new room with a floor and a door back to <paramref name="from"/>. Null if the id cannot be used.</summary>
    public RoomDefinition? AddRoom(string id, string? from = null)
    {
        if (id.Length == 0 || !char.IsAsciiLetter(id[0]) || !id.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-')) return null;
        if (game.Rooms.ContainsKey(id)) return null;
        var builder = PlatformRoomBuilder.Create(id, id).Platform(0, 560, RoomDefinition.Width).Spawn(90, 560);
        if (from is not null) builder.Door("back", 40, 560, from, open: true);
        return game.Rooms[id] = builder.Build();
    }
}
