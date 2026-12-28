using QuestSharp.Adventure.Scripting;
using QuestSharp.Adventure.Story;
using QuestSharp.Platform;
using QuestSharp.Runtime;

namespace QuestSharp.Studio.Services;

/// <summary>
/// The state of one Studio tab: the open game as a working copy of its text files. The code editor and the designer
/// both change that copy, everything that checks or plays reads it, and <see cref="Save"/> writes what differs.
/// </summary>
public sealed class StudioSession(GameCatalog catalog)
{
    private static readonly string[] ImageExtensions = [".png", ".jpg", ".jpeg", ".webp", ".gif", ".svg"];

    private Dictionary<string, string> saved = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyList<string> images = [];

    public IReadOnlyList<string> Games() => catalog.Names();
    public string? Name { get; private set; }
    public string? Folder { get; private set; }
    /// <summary>The working copy.</summary>
    public GameFiles Files { get; private set; } = new();
    /// <summary>The platform rooms of the working copy, and the list of its scene rooms.</summary>
    public GameDefinition Game { get; private set; } = new();
    public RoomEditor Editor { get; private set; } = new(new GameDefinition());
    /// <summary>The scene rooms as <c>story.bas</c> declares them; null while it does not load.</summary>
    public StoryDefinition? Story { get; private set; }
    public IReadOnlyList<StoryDiagnostic> Diagnostics { get; private set; } = [];
    public bool HasErrors => Diagnostics.Any(d => d.IsError);
    /// <summary>Grows every time the text of the files changes from outside the code editor.</summary>
    public int TextVersion { get; private set; }

    public string AssetBase => Name is null ? "" : $"games/{Uri.EscapeDataString(Name)}/assets";
    public IEnumerable<string> AllFiles() => Files.All.Keys.Concat(images);
    public static bool IsImage(string path) => ImageExtensions.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase);
    public bool IsDirty(string path) => Files[path] is { } t && (!saved.TryGetValue(path, out var s) || s != t);
    public bool AnyDirty => Files.All.Keys.Any(IsDirty);

    public IReadOnlyList<string> Languages() =>
        ["en", "it", .. Files.All.Keys.Where(f => f.StartsWith("lang/", StringComparison.OrdinalIgnoreCase))
            .Select(f => Path.GetFileNameWithoutExtension(f).ToLowerInvariant()).Where(c => c != "it" && c != "en").Distinct()];

    /// <summary>Every room of the game with its type, the start room first.</summary>
    public IReadOnlyList<(string Id, string Type)> Rooms() =>
        Game.Rooms.Keys.Select(id => (Id: id, Type: RoomTypes.Platform))
            .Concat(Game.SceneRooms.Select(id => (Id: id, Type: RoomTypes.Scene)))
            .OrderByDescending(r => r.Id.Equals(Game.Info.Start, StringComparison.OrdinalIgnoreCase))
            .ThenBy(r => r.Id, StringComparer.OrdinalIgnoreCase).ToList();

    public async Task OpenAsync(string name)
    {
        Folder = catalog.Folder(name) ?? throw new ArgumentException($"There is no game '{name}'.");
        Name = name;
        Files = GameFiles.FromDirectory(Folder);
        saved = new(Files.All, StringComparer.OrdinalIgnoreCase);
        var assets = Path.Combine(Folder, "assets");
        images = !Directory.Exists(assets) ? [] : Directory.EnumerateFiles(assets, "*", SearchOption.AllDirectories)
            .Where(IsImage).Select(f => Path.GetRelativePath(Folder, f).Replace((char)92, '/')).Order().ToList();
        Story = null;
        TextVersion++;
        await RefreshAsync();
    }

    /// <summary>The code editor reports new text.</summary>
    public void SetText(string path, string text) => Files[path] = text;

    /// <summary>The designer changed the model: write it into the working copy.</summary>
    public void Edit(Action change)
    {
        change();
        Game.Store();
        TextVersion++;
        var problems = Game.Validate();
        // script diagnostics stay as they were until the next check; model problems are replaced now
        Diagnostics = [.. Diagnostics.Where(d => d.Code != "QS0001"), .. problems.Select(AsDiagnostic)];
    }

    public void Save()
    {
        if (Folder is null) return;
        Files.SaveTo(Folder);
        saved = new(Files.All, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Reloads the model and the story from the working copy and collects every problem.</summary>
    public async Task RefreshAsync(CancellationToken ct = default)
    {
        if (Name is null) return;
        var found = new List<StoryDiagnostic>();
        var game = GameDefinition.Load(Files, out var problems);
        found.AddRange(problems.Select(AsDiagnostic));
        Game = game;
        Editor = new(game);

        foreach (var (path, text) in Files.All.Where(f => f.Key.StartsWith("lang/") && f.Key.EndsWith(".yaml")))
            try { Yaml.Read<Dictionary<string, string>>(text); }
            catch (YamlDotNet.Core.YamlException ex) { found.Add(new(path, (int)ex.Start.Line, 1, 1, true, "QS0002", ex.InnerException?.Message ?? ex.Message)); }

        var source = new GameFilesStorySource(Name, Files);
        if (Files[StoryRuntime.MainFile] is not null)
        {
            string[] external = [.. game.Rooms.Keys];
            found.AddRange(await StoryRuntime.CheckAsync(source, ct, external));
            if (!found.Any(d => d.IsError && d.File.EndsWith(".bas")))
            {
                try
                {
                    await using var runtime = await StoryRuntime.LoadAsync(source, null, null, ct, external);
                    Story = runtime.Definition;
                    foreach (var id in game.SceneRooms.Where(id => !Story.Rooms.ContainsKey(id)))
                        found.Add(new(StoryRuntime.MainFile, 1, 1, 1, true, "QS0003", $"story.bas does not declare the scene room '{id}'."));
                }
                catch (StoryLoadException ex) { found.AddRange(ex.Diagnostics); }
            }
        }
        else
        {
            if (game.SceneRooms.Count > 0) found.Add(new(GameDefinition.MainFile, 1, 1, 1, true, "QS0004", "A game with scene rooms needs a story.bas."));
            foreach (var (path, text) in Files.All.Where(f => f.Key.EndsWith(".bas")))
                found.AddRange(ScriptCheck.Errors(text).Select(e => new StoryDiagnostic(path, 1, 1, 1, true, "QS0005", e)));
        }
        Diagnostics = found.Distinct().ToList();
    }

    private static StoryDiagnostic AsDiagnostic(Problem p) => new(p.File, 1, 1, 1, true, "QS0001", p.Message);

    /// <summary>Adds a room of either type to the working copy; returns why it cannot, or null.</summary>
    public async Task<string?> NewRoomAsync(string id, string type, string? from)
    {
        id = id.Trim();
        if (id.Length == 0 || !char.IsAsciiLetter(id[0]) || !id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_'))
            return "Room id: a letter first, then letters, digits and underscore.";
        if (Game.HasRoom(id)) return $"There is already a room '{id}'.";

        if (type == RoomTypes.Platform)
        {
            var back = from is not null && Game.HasRoom(from) ? from : null;
            if (Editor.AddRoom(id, back) is null) return "That id cannot be used.";
            Game.Store();
        }
        else
        {
            Files[GameDefinition.RoomFile(id)] = "type: scene\n";
            Files[GameDefinition.HookFile(id)] = SceneTemplate(id);
            var story = Files[StoryRuntime.MainFile] ?? $"Story.Title = \"{Game.Info.Title.Replace("\"", "\"\"")}\"\n";
            var lines = story.Replace("\r", "").TrimEnd().Split('\n').ToList();
            var last = lines.FindLastIndex(l => l.TrimStart().StartsWith("Import ", StringComparison.OrdinalIgnoreCase));
            lines.Insert(last < 0 ? lines.Count : last + 1, $"Import \"rooms/{id}/room\" As {id}");
            Files[StoryRuntime.MainFile] = string.Join('\n', lines) + "\n";
        }
        TextVersion++;
        await RefreshAsync();
        return null;
    }

    private static string SceneTemplate(string id) => $$"""
        ' Scene room: {{id}}

        Dim r = Story.Room("{{id}}")
        r.Title = "{{id}}"
        r.Description = "Describe the room here."
        ' r.Exit("east", "other_room")
        ' r.Contains("some_item")

        r.Background("scenes/{{id}}.png")
        r.Player(50, 94, 36)

        Function OnVerb(g, verb, obj, target) As Boolean
            Return False
        End Function
        """.Replace("\r", "") + "\n";
}
