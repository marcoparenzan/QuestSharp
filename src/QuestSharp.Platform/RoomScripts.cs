using QBSharp.Core.Diagnostics;
using QBSharp.Core.Hosting;
using QBSharp.Core.Syntax;

namespace QuestSharp.Platform;

/// <summary>
/// The <c>Room</c> object of QBSharp programs. Room hooks see the whole room; a terminal program sees only the robots
/// and doors that the terminal controls.
/// </summary>
public sealed class RoomApi
{
    private readonly PlatformGame game;
    private readonly HashSet<string>? allowed;

    internal RoomApi(PlatformGame game, IEnumerable<string>? controls)
    {
        this.game = game;
        allowed = controls is null ? null : new(controls, StringComparer.OrdinalIgnoreCase);
    }

    public void Say(object? value) => game.Say(Text(value));
    /// <summary>Shows a value while a program is being written; programs call it as <c>Debug(value)</c>.</summary>
    public void Debug(object? value) => game.Trace(Text(value));

    private static string Text(object? value) => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "";
    public RobotApi Robot(string name)
    {
        var id = Check(name);
        return new(game, game.RobotState(id), id);
    }
    public DoorApi Door(string name) => new(game, Check(name));
    /// <summary>By id or by the name the player reads.</summary>
    public bool Has(string item) => game.Inventory.Any(i => Same(i, item) || Same(game.Texts.T(i), item));
    /// <summary>Flags are shared with every room of the game.</summary>
    public bool Flag(string name) => game.Flags.Contains(name);
    public void SetFlag(string name) => game.Flags.Add(name);
    public void ClearFlag(string name) => game.Flags.Remove(name);

    private static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    // a program may name a thing as the code does (its id) or as the player reads it; returns the id
    private string Check(string name)
    {
        var found = game.Room.Find(name)
            ?? game.Room.Elements().FirstOrDefault(e => Same(e.Name, name) || Same(game.NameOf(e), name));
        var id = found?.Id ?? name;
        if (allowed is not null && !allowed.Contains(id)) throw new InvalidOperationException($"'{name}' is not reachable from this terminal.");
        return id;
    }
}

public sealed class RobotApi
{
    private readonly PlatformGame game;
    private readonly RobotState state;

    internal RobotApi(PlatformGame game, RobotState state, string id) { this.game = game; this.state = state; Id = id; }

    public string Id { get; }
    public double X => Math.Round(state.X);
    public double Direction => state.Facing;
    public bool Running => !state.Stopped;

    public void Stop() { state.Stopped = true; game.Say("{0} stops.", Id); }
    public void Start() { state.Stopped = false; game.Say("{0} starts again.", Id); }
}

public sealed class DoorApi
{
    private readonly PlatformGame game;
    private readonly Door door;

    internal DoorApi(PlatformGame game, string id)
    {
        this.game = game;
        door = game.Room.Doors.FirstOrDefault(d => d.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"There is no door '{id}'.");
    }

    public bool IsOpen => game.IsOpen(door);

    public void Open()
    {
        if (door.Code is not null) game.Say("The lock wants a code: use Unlock(code).");
        else game.SetOpen(door, true);
    }

    public void Close() => game.SetOpen(door, false);

    public void Unlock(double code)
    {
        if (door.Code is null || code == door.Code) game.SetOpen(door, true);
        else game.Say("Wrong code.");
    }
}

/// <summary>Runs QBSharp for room hooks and terminal programs. No files, no libraries, a limited number of steps.</summary>
internal static class Scripts
{
    public const long MaximumSteps = 200_000;

    /// <summary>Run before every program, on its own, so that the program keeps its line numbers.</summary>
    private const string Prelude = """
        Function Debug(value)
            Room.Debug(value)
        End Function
        """;

    private static async Task<IScriptSession> SessionAsync(RoomApi room)
    {
        var bindings = new HostBindings();
        bindings.SetValue("Room", room);
        var options = new ScriptEngineOptions { MaximumSteps = MaximumSteps, UserLibraryDirectory = null, StandardLibraryDirectory = null };
        var session = new ScriptEngine(options: options, moduleResolver: new NoModules()).CreateSession(bindings);
        await session.ExecuteAsync(new ScriptSource(Prelude, "<prelude>"));
        return session;
    }

    /// <summary>Runs a program. Returns the error message, or null.</summary>
    public static async Task<string?> RunAsync(RoomApi room, string program, string file)
    {
        var parsed = new ScriptParser().ParseScript(new ScriptSource(program, file));
        if (parsed.Diagnostics.FirstOrDefault(d => d.Severity == DiagnosticSeverity.Error) is { } bad) return Describe(bad);
        await using var session = await SessionAsync(room);
        try { await session.ExecuteAsync(new ScriptSource(program, file)); return null; }
        catch (ScriptRuntimeException ex) { return Describe(ex.Diagnostic); }
    }

    /// <summary>Runs <paramref name="program"/> and then calls <paramref name="hook"/>, if the program declares it.</summary>
    public static async Task<string?> CallAsync(RoomApi room, string program, string file, string hook, string? argument = null)
    {
        await using var session = await SessionAsync(room);
        try
        {
            await session.ExecuteAsync(new ScriptSource(program, file));
            try { await session.EvaluateAsync(new ScriptSource(hook, "<probe>")); }
            catch (ScriptRuntimeException) { return null; }   // the room has no such hook
            session.SetVariable("__id", argument ?? "");
            await session.EvaluateAsync(new ScriptSource(argument is null ? $"{hook}(Room)" : $"{hook}(Room, __id)", "<hook>"));
            return null;
        }
        catch (ScriptRuntimeException ex) { return Describe(ex.Diagnostic); }
    }

    private static string Describe(ScriptDiagnostic d) => $"line {d.Span.Start.Line}: {d.Message}";
}

/// <summary>Syntax check of room scripts and terminal programs, for editors.</summary>
public static class ScriptCheck
{
    public static IReadOnlyList<string> Errors(string program) => new ScriptParser().ParseScript(new ScriptSource(program, "script")).Diagnostics
        .Where(d => d.Severity == DiagnosticSeverity.Error)
        .Select(d => $"line {d.Span.Start.Line}: {d.Message}").ToList();
}

/// <summary>Room programs cannot import anything.</summary>
internal sealed class NoModules : QBSharp.Core.Modules.IModuleResolver
{
    public ValueTask<QBSharp.Core.Modules.ResolvedModule> ResolveAsync(QBSharp.Core.Modules.ModuleRequest request, CancellationToken cancellationToken = default) =>
        throw new FileNotFoundException($"Import is not available here ('{request.Name}').");
}
