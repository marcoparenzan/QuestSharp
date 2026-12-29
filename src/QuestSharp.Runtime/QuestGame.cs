using System.Diagnostics;
using QuestSharp.Adventure.Parsing;
using QuestSharp.Adventure.Play;
using QuestSharp.Adventure.Scripting;
using QuestSharp.Platform;

namespace QuestSharp.Runtime;

/// <summary>A line the player reads.</summary>
/// <param name="Kind">user (what they typed), sys (the intro), room, out, win or err.</param>
public sealed record LogLine(string Kind, string Text);

public sealed record QuestOptions
{
    public string Language { get; init; } = "en";
    /// <summary>Start somewhere else than the game's start room (the Studio's "play this room").</summary>
    public string? StartRoom { get; init; }
    public IReadOnlyList<string> Inventory { get; init; } = [];
    public IReadOnlyList<string> Flags { get; init; } = [];
    /// <summary>Parser of the scene rooms; the local rules when null.</summary>
    public IGameParser? Parser { get; init; }
}

/// <summary>
/// One play-through of a whole game. Scene rooms are played by a <see cref="GameSession"/>, platform rooms by a
/// <see cref="PlatformGame"/>; inventory, flags and the log are common, and an exit can lead from one kind to the other.
/// Not thread-safe: one call at a time.
/// </summary>
public sealed class QuestGame : IAsyncDisposable
{
    private readonly List<LogLine> log = [];
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly SharedState shared = new();
    private PlatformGame platform = null!;
    private int platformRead;
    private int working;
    private TimeSpan played;   // before the save this game was restored from

    private QuestGame(GameDefinition definition) => Definition = definition;

    public GameDefinition Definition { get; }
    public string Language => platform.Texts.Language;
    public string Title => T(Definition.Info.Title);
    public IReadOnlyList<LogLine> Log => log;
    /// <summary>The type of the room the player is in (see <see cref="RoomTypes"/>).</summary>
    public string RoomType { get; private set; } = RoomTypes.Platform;
    public string RoomId => InScene ? Scene!.State.RoomId : platform.Room.Id;
    public bool InScene => RoomType == RoomTypes.Scene;
    /// <summary>The engine of the scene rooms; null when the game has none.</summary>
    public GameSession? Scene { get; private set; }
    /// <summary>The engine of the platform rooms. Look at it only when <see cref="InScene"/> is false.</summary>
    public PlatformGame Platform => platform;
    public bool Won => platform.Won || Scene?.State.Won == true;
    public bool Ended => platform.Won || Scene?.State.Ended == true;
    /// <summary>Time since the start, stopped when the game ends.</summary>
    public TimeSpan Elapsed => played + clock.Elapsed;
    public int Moves => Scene?.State.Moves ?? 0;
    public int Caught => platform.Caught;
    public IEnumerable<string> InventoryNames => shared.Inventory.Select(i => Scene?.Story.Entities.ContainsKey(i) == true ? Scene.NameOf(i) : T(i));
    /// <summary>True while a command, a frame or a program is running: not the moment to save.</summary>
    public bool Busy => working > 0;
    /// <summary>Changes when the log, the room or the console change.</summary>
    public int Revision { get; private set; }

    public string T(string text) => platform.Texts.T(text);

    public static async Task<QuestGame> StartAsync(GameFiles files, QuestOptions? options = null, CancellationToken ct = default)
    {
        options ??= new();
        var definition = GameDefinition.Load(files, out var problems);
        if (problems.Count > 0) throw new ArgumentException(string.Join(" | ", problems));
        var start = options.StartRoom ?? definition.Info.Start;
        if (!definition.HasRoom(start)) throw new ArgumentException($"There is no room '{start}'.");

        var game = new QuestGame(definition);
        var language = options.Language.ToLowerInvariant();
        foreach (var flag in options.Flags) game.shared.Flags.Add(flag);
        var inScene = definition.SceneRooms.Contains(start);
        IReadOnlyDictionary<string, string> texts = language != "en" && files[$"lang/{language}.yaml"] is { } yaml
            ? Yaml.Read<Dictionary<string, string>>(yaml) : new Dictionary<string, string>();

        if (definition.SceneRooms.Count > 0)
        {
            if (files[StoryRuntime.MainFile] is null) throw new ArgumentException("A game with scene rooms needs a story.bas.");
            game.Scene = await GameSession.StartAsync(new GameFilesStorySource(definition.Info.Title, files), options.Parser, new()
            {
                Room = inScene ? start : null,
                Nowhere = !inScene,
                ShowIntro = definition.Info.Intro.Length == 0 && options.StartRoom is null,
                Language = language,
                Inventory = options.Inventory,
                Shared = game.shared,
                ExternalRooms = [.. definition.Rooms.Keys],
                Texts = texts,
            }, ct);
            var missing = definition.SceneRooms.FirstOrDefault(id => !game.Scene.Story.Rooms.ContainsKey(id));
            if (missing is not null) throw new ArgumentException($"story.bas does not declare the scene room '{missing}'.");
            texts = game.Scene.Loc.Pack.Texts;
        }
        else game.shared.Inventory.AddRange(options.Inventory);

        game.platform = PlatformGame.Create(definition, game.shared, language, texts);
        if (definition.Info.Intro.Length > 0 && options.StartRoom is null) game.Add("sys", game.T(definition.Info.Intro));

        if (inScene)
        {
            game.RoomType = RoomTypes.Scene;
            foreach (var line in game.Scene!.StartLines) game.Add(line.StartsWith("==") ? "room" : "sys", line);
        }
        else
        {
            await game.platform.ArriveAsync(start);
            game.ReadPlatform();
        }
        await game.SettleAsync(ct);
        return game;
    }

    private const int SavedLines = 200;

    /// <summary>The play-through as it is now. Not while <see cref="Busy"/>.</summary>
    public GameSave Save()
    {
        if (Busy) throw new InvalidOperationException("The game cannot be saved while it is running a command.");
        return new()
        {
            Game = Definition.Info.Title,
            RoomType = RoomType,
            RoomId = RoomId,
            Inventory = [.. shared.Inventory],
            Flags = [.. shared.Flags],
            Log = [.. log.TakeLast(SavedLines)],
            ElapsedSeconds = Elapsed.TotalSeconds,
            Scene = Scene?.Save(),
            Platform = platform.Save(),
        };
    }

    /// <summary>
    /// Replaces this play-through with a saved one of the same game. No hook runs again. Throws, leaving the game as it
    /// was, when the save does not fit the game as it is now.
    /// </summary>
    public void Restore(GameSave save)
    {
        if (Busy) throw new InvalidOperationException("A game cannot be loaded while it is running a command.");
        var inScene = save.RoomType == RoomTypes.Scene;
        var fits = save.Version == GameSave.CurrentVersion
            && save.Game == Definition.Info.Title
            && (inScene
                ? Scene is not null && save.Scene?.RoomId == save.RoomId && Definition.SceneRooms.Contains(save.RoomId)
                : save.RoomType == RoomTypes.Platform && save.Platform.RoomId == save.RoomId && Definition.Rooms.ContainsKey(save.RoomId))
            && (Scene is null || save.Scene is not null)
            && (save.Platform.RoomId is null || (Definition.Rooms.ContainsKey(save.Platform.RoomId) && save.Platform.Rooms.ContainsKey(save.Platform.RoomId)));
        if (!fits) throw new ArgumentException("The saved game does not match this game.");

        platform.Restore(save.Platform);
        Scene?.Restore(save.Scene!);
        shared.Inventory.Clear();
        shared.Inventory.AddRange(save.Inventory);
        shared.Flags.Clear();
        shared.Flags.UnionWith(save.Flags);
        log.Clear();
        log.AddRange(save.Log);
        platformRead = 0;
        platformRevision = platform.Revision;
        RoomType = save.RoomType;
        LastParser = "";
        played = TimeSpan.FromSeconds(save.ElapsedSeconds);
        if (Ended) clock.Reset();
        else clock.Restart();
        Revision++;
    }

    // marks the game busy until disposed
    private Work Working()
    {
        working++;
        return new(this);
    }

    private readonly struct Work(QuestGame game) : IDisposable
    {
        public void Dispose() => game.working--;
    }

    /// <summary>A typed command, in whatever room the player is.</summary>
    public async Task SubmitAsync(string input, CancellationToken ct = default)
    {
        input = input.Trim();
        if (input.Length == 0) return;
        using var work = Working();
        Add("user", "> " + input);
        if (InScene)
        {
            var turn = await Scene!.SubmitAsync(input, ct);
            LastParser = turn.Command.Source;
            foreach (var line in turn.Lines) Add(turn is { Ended: true, Won: true } ? "win" : "out", line);
        }
        else
        {
            Commands.Submit(platform, input);
            await platform.FlushAsync();
            ReadPlatform();
        }
        await SettleAsync(ct);
    }

    /// <summary>Which parser understood the last command of a scene room.</summary>
    public string LastParser { get; private set; } = "";

    /// <summary>One animation frame of a platform room. Returns what to draw, or null in a scene room.</summary>
    public async Task<Frame?> TickAsync(double seconds, Input input)
    {
        if (InScene) return null;
        using var work = Working();
        platform.Tick(seconds, input);
        await platform.FlushAsync();
        ReadPlatform();
        await SettleAsync();
        return InScene ? null : platform.Frame();
    }

    public async Task ClickAsync(double x, double y, string? verb = null)
    {
        if (InScene) return;
        using var work = Working();
        platform.Click(x, y, verb);
        await platform.FlushAsync();
        ReadPlatform();
        await SettleAsync();
    }

    /// <summary>Runs a program on the open terminal. Returns what happened, one line per message.</summary>
    public async Task<IReadOnlyList<string>> RunProgramAsync(string program)
    {
        if (InScene) return [];
        using var work = Working();
        var output = await platform.RunProgramAsync(program);
        ReadPlatform();
        await SettleAsync();
        return output;
    }

    public void CloseConsole()
    {
        platform.CloseConsole();
        Revision++;
    }

    private void Add(string kind, string text)
    {
        log.Add(new(kind, text));
        Revision++;
    }

    private void ReadPlatform()
    {
        while (platformRead < platform.Log.Count)
        {
            var line = platform.Log[platformRead++];
            Add(line.StartsWith("==") ? "room" : "out", line);
        }
        if (platform.Revision != platformRevision) { platformRevision = platform.Revision; Revision++; }
    }

    private int platformRevision;

    // an exit towards a room of the other type: the other engine takes the player in
    private async Task SettleAsync(CancellationToken ct = default)
    {
        for (var i = 0; i < 8; i++)
        {
            if (!InScene && platform.Departure is { } toScene)
            {
                RoomType = RoomTypes.Scene;
                foreach (var line in await Scene!.ArriveAsync(toScene, ct)) Add(line.StartsWith("==") ? "room" : "out", line);
            }
            else if (InScene && Scene!.Departure is { } toPlatform)
            {
                RoomType = RoomTypes.Platform;
                await platform.ArriveAsync(toPlatform);
                ReadPlatform();
            }
            else break;
        }
        if (Ended) clock.Stop();
    }

    public async ValueTask DisposeAsync()
    {
        if (Scene is not null) await Scene.DisposeAsync();
    }
}
