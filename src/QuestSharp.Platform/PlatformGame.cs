using System.Globalization;

namespace QuestSharp.Platform;

public static class PlatformVerbs
{
    public const string Examine = "examine", Search = "search", Use = "use", Open = "open", Walk = "walk";
}

/// <summary>Position of a robot during play.</summary>
public sealed class RobotState
{
    public double X { get; set; }
    public int Facing { get; set; } = 1;
    public bool Stopped { get; set; }
}

/// <summary>What changes in a room and survives leaving it.</summary>
internal sealed class RoomState
{
    public Dictionary<string, RobotState> Robots { get; } = new(StringComparer.OrdinalIgnoreCase);
    public HashSet<string> Searched { get; } = new(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, bool> Doors { get; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// One play session of a platform game. It is pure simulation: feed it <see cref="Tick"/> and commands, draw
/// <see cref="Frame"/>. After either, await <see cref="FlushAsync"/> to run the room scripts they triggered.
/// </summary>
public sealed class PlatformGame
{
    public const double WalkSpeed = 220, JumpSpeed = 540, Gravity = 1400;
    private const double Reach = 55, SearchSeconds = 2, Step = 1d / 120;

    private readonly Dictionary<string, RoomState> states = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<Func<Task>> pending = new();
    private readonly List<string> log = [];
    private readonly SharedState shared;
    private RoomState state = null!;
    private double x, y, vy, grace, progress;
    private int facing = 1;
    private bool grounded = true, walking, useHeld;
    private Furniture? searching;
    private (double X, string Verb, Element? Target)? order;

    private PlatformGame(GameDefinition definition, Texts texts, SharedState shared) { Definition = definition; Texts = texts; this.shared = shared; }

    private List<string> inventory => shared.Inventory;
    internal ISet<string> Flags => shared.Flags;

    public GameDefinition Definition { get; }
    public Texts Texts { get; }
    public RoomDefinition Room { get; private set; } = null!;
    public IReadOnlyList<string> Log => log;
    public IReadOnlyList<string> Inventory => inventory;
    /// <summary>Set when a door leads to a room that is not a platform room: whoever runs the whole game takes over.</summary>
    public string? Departure { get; private set; }
    /// <summary>The terminal whose console is open, if any.</summary>
    public Device? Console { get; private set; }
    public bool Won { get; private set; }
    /// <summary>Seconds played until now, or until the victory.</summary>
    public double PlayTime { get; private set; }
    /// <summary>How many times a robot caught the player.</summary>
    public int Caught { get; private set; }
    /// <summary>Changes whenever text, inventory, console or victory change.</summary>
    public int Revision { get; private set; }
    public double X => x;
    public double Y => y;

    /// <param name="startRoom">Start somewhere else than the game's start room (the Studio's "play this room").</param>
    public static async Task<PlatformGame> StartAsync(GameDefinition definition, string? language = null, string? startRoom = null, IEnumerable<string>? inventory = null)
    {
        var room = startRoom ?? definition.Info.Start;
        if (!definition.Rooms.ContainsKey(room)) throw new ArgumentException($"There is no room '{room}'.");
        var game = new PlatformGame(definition, new Texts(definition.Files, language), new SharedState());
        game.inventory.AddRange(inventory ?? []);
        if (definition.Info.Intro.Length > 0) game.Say(definition.Info.Intro);
        game.Enter(definition.Rooms[room], null);
        await game.FlushAsync();
        return game;
    }

    /// <summary>A game that shares inventory and flags with other rooms; the player is nowhere until <see cref="ArriveAsync"/>.</summary>
    public static PlatformGame Create(GameDefinition definition, SharedState shared, string? language = null, IReadOnlyDictionary<string, string>? texts = null) =>
        new(definition, new Texts(definition.Files, language, texts), shared);

    /// <summary>Puts the player into a room, at its spawn point unless told otherwise.</summary>
    public async Task ArriveAsync(string room, Point? at = null)
    {
        if (!Definition.Rooms.TryGetValue(room, out var next)) throw new ArgumentException($"There is no platform room '{room}'.");
        Departure = null;
        useHeld = true;
        Enter(next, at);
        await FlushAsync();
    }

    public void Say(string text, params object[] args)
    {
        var line = Texts.T(text);
        log.Add(args.Length == 0 ? line : string.Format(CultureInfo.InvariantCulture, line, args));
        Revision++;
    }

    /// <summary>A value a program wants to look at: shown as it is, never translated or formatted.</summary>
    internal void Trace(string line)
    {
        log.Add("> " + line);
        Revision++;
    }

    public async Task FlushAsync()
    {
        while (pending.TryDequeue(out var action)) await action();
    }

    // ---- save and load ----

    /// <summary>
    /// What this game would need to go on from here. A search in progress, a walk ordered by a click and an open
    /// console are not kept. Inventory and flags belong to <see cref="SharedState"/>.
    /// </summary>
    public PlatformSave Save() => new()
    {
        RoomId = Room?.Id,
        X = x, Y = y, Vy = vy, Grounded = grounded, Facing = facing,
        Rooms = states.ToDictionary(s => s.Key, s => new RoomSave
        {
            Robots = s.Value.Robots.ToDictionary(r => r.Key, r => new RobotState { X = r.Value.X, Facing = r.Value.Facing, Stopped = r.Value.Stopped }),
            Searched = [.. s.Value.Searched],
            Doors = new(s.Value.Doors),
        }),
        Won = Won, PlayTime = PlayTime, Caught = Caught,
    };

    /// <summary>Puts the game back where <see cref="Save"/> was taken. No hook runs; the log starts empty.</summary>
    public void Restore(PlatformSave save)
    {
        if (save.RoomId is not null && !Definition.Rooms.ContainsKey(save.RoomId)) throw new ArgumentException($"There is no platform room '{save.RoomId}'.");

        states.Clear();
        foreach (var (id, saved) in save.Rooms)
        {
            if (!Definition.Rooms.TryGetValue(id, out var room)) continue;
            var known = states[room.Id] = new RoomState();
            foreach (var robot in room.Robots)
            {
                var r = saved.Robots.GetValueOrDefault(robot.Id);
                // the patrol may have been edited since the game was saved
                known.Robots[robot.Id] = r is null
                    ? new() { X = robot.X }
                    : new() { X = Math.Clamp(r.X, Math.Min(robot.From, robot.To), Math.Max(robot.From, robot.To)), Facing = r.Facing, Stopped = r.Stopped };
            }
            known.Searched.UnionWith(saved.Searched);
            foreach (var (door, open) in saved.Doors) known.Doors[door] = open;
        }

        pending.Clear();
        log.Clear();
        Room = save.RoomId is null ? null! : Definition.Rooms[save.RoomId];
        state = save.RoomId is null ? null! : states.TryGetValue(Room.Id, out var current) ? current : throw new ArgumentException($"The save has no state for the room '{Room.Id}'.");
        (x, y, vy, grounded, facing, walking) = (save.X, save.Y, save.Vy, save.Grounded, save.Facing, false);
        order = null;
        StopSearching();
        Console = null;
        Departure = null;
        useHeld = true;
        grace = 1.5;
        (Won, PlayTime, Caught) = (save.Won, save.PlayTime, save.Caught);
        Revision++;
    }

    // ---- simulation ----

    public void Tick(double seconds, Input input)
    {
        var usePressed = input.Use && !useHeld;
        useHeld = input.Use;
        if (Won || Departure is not null) return;
        seconds = Math.Clamp(seconds, 0, 0.1);
        PlayTime += seconds;
        while (seconds > 0)
        {
            var dt = Math.Min(Step, seconds);
            seconds -= dt;
            Advance(dt, input);
        }
        if (usePressed && Console is null && grounded && Nearest() is { } near) Interact(near);
    }

    private void Advance(double dt, Input input)
    {
        if (Console is { PausesWorld: true }) return;
        MoveRobots(dt);
        if (Console is null) MovePlayer(dt, input);
        CheckRobots(dt);
    }

    private void MoveRobots(double dt)
    {
        foreach (var robot in Room.Robots)
        {
            var s = state.Robots[robot.Id];
            if (s.Stopped) continue;
            s.X += robot.Speed * s.Facing * dt;
            if (s.X >= robot.To) { s.X = robot.To; s.Facing = -1; }
            else if (s.X <= robot.From) { s.X = robot.From; s.Facing = 1; }
        }
    }

    private void MovePlayer(double dt, Input input)
    {
        var dir = (input.Right ? 1 : 0) - (input.Left ? 1 : 0);
        if (dir != 0 || input.Jump) { order = null; StopSearching(); }

        if (order is { } o && grounded)
        {
            var distance = o.X - x;
            if (Math.Abs(distance) <= WalkSpeed * dt)
            {
                x = o.X;
                order = null;
                if (o.Target is { } target) Act(o.Verb, target);
            }
            else dir = Math.Sign(distance);
        }

        walking = dir != 0;
        if (dir != 0)
        {
            facing = dir;
            x = Math.Clamp(x + dir * WalkSpeed * dt, 16, RoomDefinition.Width - 16);
        }

        if (grounded && input.Jump) { grounded = false; vy = -JumpSpeed; }
        else if (grounded && !Room.Platforms.Any(p => p.Covers(x) && Math.Abs(p.Y - y) < 0.5)) { grounded = false; vy = 0; }

        if (!grounded)
        {
            vy += Gravity * dt;
            var next = y + vy * dt;
            var landing = vy < 0 ? null : Room.Platforms.Where(p => p.Covers(x) && p.Y >= y - 0.5 && p.Y <= next).MinBy(p => p.Y);
            if (landing is null) y = next;
            else { y = landing.Y; vy = 0; grounded = true; }
            if (y > RoomDefinition.Height + 100) Respawn();
        }

        if (searching is not null && (progress += dt / SearchSeconds) >= 1) FinishSearch();
    }

    private void CheckRobots(double dt)
    {
        if (grace > 0) { grace -= dt; return; }
        foreach (var robot in Room.Robots)
        {
            var s = state.Robots[robot.Id];
            if (s.Stopped || Math.Abs(s.X - x) >= 30 || Math.Abs(robot.Y - y) >= 40) continue;
            Caught++;
            Say("A robot catches you!");
            Respawn();
            return;
        }
    }

    private void Respawn()
    {
        Place(Room.Spawn);
        Console = null;
        grace = 1.5;
    }

    private void Place(Point at)
    {
        (x, y, vy, grounded, walking) = (at.X, at.Y, 0, true, false);
        order = null;
        StopSearching();
    }

    // ---- rooms ----

    private void Enter(RoomDefinition room, Point? arrive)
    {
        var first = !states.TryGetValue(room.Id, out var known);
        if (first)
        {
            known = new RoomState();
            foreach (var r in room.Robots) known.Robots[r.Id] = new() { X = r.X };
            states[room.Id] = known;
        }
        Room = room;
        state = known!;
        Console = null;
        Place(arrive ?? room.Spawn);
        grace = 1.5;

        Say("== {0} ==", Texts.T(room.Name));
        if (first && room.FirstEnter.Length > 0) Say(room.FirstEnter);
        if (room.Description.Length > 0) Say(room.Description);
        if (first) Hook("OnEnter", null);
    }

    private void Hook(string name, string? argument)
    {
        var file = GameDefinition.HookFile(Room.Id);
        if (Definition.Files[file] is not { } program) return;
        var room = Room;
        pending.Enqueue(async () =>
        {
            if (room != Room) return;
            if (await Scripts.CallAsync(new RoomApi(this, null), program, file, name, argument) is { } error) Say($"{file}: {error}");
        });
    }

    internal RobotState RobotState(string id) =>
        state.Robots.TryGetValue(id, out var s) ? s : throw new InvalidOperationException($"There is no robot '{id}'.");

    public bool IsOpen(Door door) => state.Doors.GetValueOrDefault(door.Id, door.Open);

    internal void SetOpen(Door door, bool open)
    {
        if (IsOpen(door) == open) return;
        state.Doors[door.Id] = open;
        Say(open ? "The {0} opens." : "The {0} closes.", NameOf(door));
    }

    public string NameOf(Element e) => Texts.T(e.Name.Length > 0 ? e.Name : e.Id);

    // ---- commands ----

    /// <summary>The thing within reach, the closest first.</summary>
    public Element? Nearest() => Room.Elements()
        .Where(e => e is not Robot && Within(e))
        .MinBy(e => Math.Abs(e.X - x));

    private bool Within(Element e) => Math.Abs(e.X - x) <= Reach && Math.Abs(e.Y - y) < 1;

    /// <summary>What a plain "use" means for a thing.</summary>
    public static string DefaultVerb(Element e) => e switch
    {
        Furniture => PlatformVerbs.Search,
        Device => PlatformVerbs.Use,
        Door => PlatformVerbs.Open,
        _ => PlatformVerbs.Examine,
    };

    /// <summary>
    /// The single entry point for keys, clicks and typed commands. Examining works from anywhere; anything else needs
    /// the player to be there: on the same surface they walk to it first, otherwise they are too far.
    /// </summary>
    public void Command(string verb, Element target)
    {
        if (Won || Console is not null) return;
        if (verb == PlatformVerbs.Examine) { Examine(target); return; }
        if (grounded && Within(target)) { order = null; Act(verb, target); }
        else if (grounded && Surface()?.Covers(target.X) == true && Math.Abs(target.Y - y) < 1)
        {
            StopSearching();
            order = (target.X, verb, target);
        }
        else Say("You are too far from the {0}.", NameOf(target));
    }

    /// <summary>Walks to a point of the surface the player stands on; other points are ignored.</summary>
    public void WalkTo(double toX, double toY)
    {
        if (Won || Console is not null || !grounded || Surface() is not { } p || !p.Covers(toX)) return;
        if (toY > y + 20 || toY < y - 100) return;
        StopSearching();
        order = (toX, PlatformVerbs.Walk, null);
    }

    /// <summary>A click: with a verb it acts on the thing under the pointer, without one it walks or uses.</summary>
    public void Click(double atX, double atY, string? verb = null)
    {
        var hit = Room.Elements().LastOrDefault(e =>
        {
            var ex = e is Robot ? state.Robots[e.Id].X : e.X;
            return Math.Abs(atX - ex) <= 32 && atY <= e.Y && atY >= e.Y - 80;
        });
        if (hit is null) WalkTo(atX, atY);
        else Command(verb ?? DefaultVerb(hit), hit);
    }

    private Platform? Surface() => Room.Platforms.FirstOrDefault(p => p.Covers(x) && Math.Abs(p.Y - y) < 0.5);

    private void Interact(Element e) => Act(DefaultVerb(e), e);

    private void Examine(Element e)
    {
        Say(e.Description.Length > 0 ? e.Description : NameOf(e));
        if (e is Furniture f && state.Searched.Contains(f.Id)) Say("You already searched it.");
    }

    private void Act(string verb, Element target)
    {
        switch (target)
        {
            case Furniture f when verb is PlatformVerbs.Search or PlatformVerbs.Use or PlatformVerbs.Open:
                StartSearch(f);
                break;
            case Device d when verb is PlatformVerbs.Use or PlatformVerbs.Open or PlatformVerbs.Search:
                UseDevice(d);
                break;
            case Door door when verb is PlatformVerbs.Use or PlatformVerbs.Open:
                Go(door);
                break;
            default:
                Examine(target);
                break;
        }
    }

    private void StartSearch(Furniture f)
    {
        if (searching == f) return;
        if (state.Searched.Contains(f.Id))
        {
            Say("You already searched it.");
            if (f.Found.Length > 0) Say(f.Found);
            return;
        }
        (searching, progress, walking) = (f, 0, false);
        Say("You search the {0}...", NameOf(f));
    }

    private void StopSearching() => (searching, progress) = (null, 0);

    private void FinishSearch()
    {
        var f = searching!;
        StopSearching();
        state.Searched.Add(f.Id);
        Say(f.Found.Length > 0 ? f.Found : "Nothing useful.");
        if (f.Gives.Length > 0 && !inventory.Contains(f.Gives, StringComparer.OrdinalIgnoreCase))
        {
            inventory.Add(f.Gives);
            Say("Taken: {0}.", Texts.T(f.Gives));
        }
    }

    private void UseDevice(Device d)
    {
        if (d.Requires.Length > 0 && !inventory.Contains(d.Requires, StringComparer.OrdinalIgnoreCase))
        {
            Say("You need: {0}.", Texts.T(d.Requires));
            return;
        }
        StopSearching();
        order = null;
        walking = false;
        if (d.Kind.Equals("terminal", StringComparison.OrdinalIgnoreCase)) { Console = d; Revision++; }
        else
        {
            if (d.Description.Length > 0) Say(d.Description);
            Hook("OnUse", d.Id);
        }
    }

    private void Go(Door door)
    {
        if (!IsOpen(door))
        {
            Say(door.Code is null ? "The door is locked." : "It wants a code: open it from a terminal with Unlock(code).");
            return;
        }
        if (door.To == Door.Exit)
        {
            Won = true;
            Say("You did it: you are out.");
        }
        else if (Definition.Rooms.TryGetValue(door.To, out var next)) Enter(next, door.Arrive);
        else { order = null; StopSearching(); Departure = door.To; Revision++; }
    }

    // ---- the console ----

    /// <summary>Runs a program on the open terminal. Returns what happened, one line per message.</summary>
    public async Task<IReadOnlyList<string>> RunProgramAsync(string program)
    {
        if (Console is not { } terminal) return [];
        var from = log.Count;
        var error = await Scripts.RunAsync(new RoomApi(this, terminal.Controls), program, "terminal");
        Say(error ?? "Program finished.");
        await FlushAsync();
        return log.Skip(from).ToList();
    }

    public void CloseConsole()
    {
        if (Console is null) return;
        Console = null;
        Revision++;
    }

    // ---- view ----

    public Frame Frame()
    {
        var sprites = Room.Elements().Select(e => e switch
        {
            Door d => new Sprite(e.Id, "door", d.Code.HasValue ? "vault" : "", e.X, e.Y, IsOpen(d) ? "open" : "", NameOf(e)),
            Furniture f => new Sprite(e.Id, "furniture", f.Kind, e.X, e.Y, state.Searched.Contains(e.Id) ? "searched" : "", NameOf(e), Progress: searching == f ? progress : 0),
            Device d => new Sprite(e.Id, "device", d.Kind, e.X, e.Y, "", NameOf(e)),
            Robot r => new Sprite(e.Id, "robot", r.Kind, state.Robots[e.Id].X, e.Y, state.Robots[e.Id].Stopped ? "stopped" : "", NameOf(e), state.Robots[e.Id].Facing),
            _ => throw new InvalidOperationException($"Unknown room element '{e.Id}'."),
        }).ToList();
        return new(Room.Id, Room.Platforms, sprites, new(x, y, facing, walking, !grounded), Revision)
        {
            Backdrop = Room.Backdrop,
        };
    }
}
