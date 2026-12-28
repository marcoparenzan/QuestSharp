using System.Text.RegularExpressions;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace QuestSharp.Platform;

/// <summary>YAML reading and writing, with camelCase keys and default values left out.</summary>
public static class Yaml
{
    private static readonly IDeserializer Reader = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance).Build();

    private static readonly ISerializer Writer = new SerializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitDefaults | DefaultValuesHandling.OmitEmptyCollections)
        .Build();

    public static T Read<T>(string text) where T : new() => Reader.Deserialize<T>(text) ?? new T();
    public static string Write(object value) => Writer.Serialize(value);
}

/// <summary>A problem found in a game folder.</summary>
public sealed record Problem(string File, string Message)
{
    public override string ToString() => $"{File}: {Message}";
}

/// <summary>A loaded game: <c>game.yaml</c>, its rooms and the files they come from.</summary>
public sealed partial class GameDefinition
{
    public const string MainFile = "game.yaml";

    public GameInfo Info { get; set; } = new();
    public Dictionary<string, RoomDefinition> Rooms { get; } = new(StringComparer.OrdinalIgnoreCase);
    public GameFiles Files { get; set; } = new();

    public static string RoomFile(string id) => $"rooms/{id}/room.yaml";
    public static string HookFile(string id) => $"rooms/{id}/room.bas";

    /// <summary>Loads what can be read; files that cannot be parsed are reported in <paramref name="problems"/>.</summary>
    public static GameDefinition Load(GameFiles files, out IReadOnlyList<Problem> problems)
    {
        var found = new List<Problem>();
        var game = new GameDefinition { Files = files };
        if (files[MainFile] is { } main) game.Info = Parse<GameInfo>(MainFile, main, found) ?? new();
        else found.Add(new(MainFile, "The game has no game.yaml."));

        foreach (var (path, text) in files.All)
        {
            var match = RoomPath().Match(path);
            if (!match.Success || Parse<RoomDefinition>(path, text, found) is not { } room) continue;
            room.Id = match.Groups[1].Value;
            game.Rooms[room.Id] = room;
        }
        found.AddRange(game.Validate());
        problems = found;
        return game;
    }

    private static T? Parse<T>(string file, string text, List<Problem> problems) where T : class, new()
    {
        try { return Yaml.Read<T>(text); }
        catch (YamlException ex)
        {
            problems.Add(new(file, $"line {ex.Start.Line}: {ex.InnerException?.Message ?? ex.Message}"));
            return null;
        }
    }

    /// <summary>
    /// Writes game.yaml and the room files from the model back into <see cref="Files"/>. A file whose content did not
    /// change keeps its text, comments included; a rewritten file loses its comments.
    /// </summary>
    public GameFiles Store()
    {
        Put(MainFile, Info);
        foreach (var room in Rooms.Values) Put(RoomFile(room.Id), room);
        return Files;
    }

    private void Put<T>(string file, T value) where T : class, new()
    {
        var text = Yaml.Write(value);
        if (Files[file] is { } old && Parse<T>(file, old, []) is { } parsed && Yaml.Write(parsed) == text) return;
        Files[file] = text;
    }

    /// <summary>Checks the references between files.</summary>
    public IReadOnlyList<Problem> Validate()
    {
        var found = new List<Problem>();
        if (!Rooms.ContainsKey(Info.Start)) found.Add(new(MainFile, $"The start room '{Info.Start}' does not exist."));

        var items = Rooms.Values.SelectMany(r => r.Furniture).Select(f => f.Gives).Where(i => i.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var room in Rooms.Values)
        {
            void Add(string message) => found.Add(new(RoomFile(room.Id), message));

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in room.Elements())
            {
                if (!Identifier().IsMatch(e.Id)) Add($"'{e.Id}' is not a valid id (letters, digits, '_').");
                else if (!seen.Add(e.Id)) Add($"The id '{e.Id}' is used twice.");
            }
            if (!Stands(room, room.Spawn.X, room.Spawn.Y)) Add("The spawn point is not on a platform.");
            foreach (var e in room.Elements().Where(e => !Stands(room, e.X, e.Y))) Add($"'{e.Id}' does not stand on a platform.");
            foreach (var r in room.Robots.Where(r => r.From > r.To || r.X < r.From || r.X > r.To))
                Add($"Robot '{r.Id}' must have from <= x <= to.");
            foreach (var d in room.Doors.Where(d => d.To != Door.Exit && !Rooms.ContainsKey(d.To)))
                Add($"Door '{d.Id}' leads to '{d.To}', which does not exist.");
            foreach (var d in room.Devices)
            {
                if (d.Requires.Length > 0 && !items.Contains(d.Requires))
                    Add($"Device '{d.Id}' requires '{d.Requires}', which no furniture gives.");
                foreach (var id in d.Controls.Where(id => room.Find(id) is not (Robot or Door)))
                    Add($"Device '{d.Id}' controls '{id}', which is not a robot or a door of this room.");
            }
        }
        return found;
    }

    private static bool Stands(RoomDefinition room, double x, double y) =>
        room.Platforms.Any(p => p.Covers(x) && Math.Abs(p.Y - y) < 0.5);

    [GeneratedRegex("^rooms/([A-Za-z][A-Za-z0-9_-]*)/room\\.yaml$", RegexOptions.IgnoreCase)]
    private static partial Regex RoomPath();

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_]*$")]
    private static partial Regex Identifier();
}
