namespace QuestSharp;

/// <summary>
/// The text files of a game folder, by relative path with forward slashes. Everything the runtime needs is text,
/// so the same object is read from disk on the server and filled from a download in the browser.
/// </summary>
public sealed class GameFiles
{
    private readonly SortedDictionary<string, string> files = new(StringComparer.OrdinalIgnoreCase);

    public GameFiles() { }
    public GameFiles(IEnumerable<KeyValuePair<string, string>> content)
    {
        foreach (var (path, text) in content) this[path] = text;
    }

    public string? this[string path]
    {
        get => files.TryGetValue(path, out var t) ? t : null;
        set { if (value is null) files.Remove(path); else files[path] = value; }
    }

    public IReadOnlyDictionary<string, string> All => files;

    private static readonly string[] Extensions = [".yaml", ".bas"];

    public static GameFiles FromDirectory(string folder) => new(
        Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories)
            .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
            .Select(f => KeyValuePair.Create(Path.GetRelativePath(folder, f).Replace((char)92, '/'), File.ReadAllText(f))));

    /// <summary>Writes the files that differ from what is on disk. Returns the paths written.</summary>
    public IReadOnlyList<string> SaveTo(string folder)
    {
        var written = new List<string>();
        foreach (var (path, text) in files)
        {
            var full = Path.GetFullPath(Path.Combine(folder, path));
            if (!full.StartsWith(Path.GetFullPath(folder) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException($"'{path}' leaves the game folder.");
            if (File.Exists(full) && File.ReadAllText(full) == text) continue;
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            File.WriteAllText(full, text);
            written.Add(path);
        }
        return written;
    }
}

/// <summary>The games available on disk: the folders that contain a <c>game.yaml</c>.</summary>
public sealed class GameCatalog(string root)
{
    public const string MainFile = "game.yaml";

    public string Root { get; } = Path.GetFullPath(root);

    public IReadOnlyList<string> Names() =>
        !Directory.Exists(Root) ? [] :
        Directory.EnumerateDirectories(Root)
            .Where(d => File.Exists(Path.Combine(d, MainFile)))
            .Select(d => Path.GetFileName(d)!)
            .Order(StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>The folder of an existing game, or null. Only names listed by <see cref="Names"/> are accepted.</summary>
    public string? Folder(string name) =>
        Names().FirstOrDefault(n => n.Equals(name, StringComparison.OrdinalIgnoreCase)) is { } n ? Path.Combine(Root, n) : null;

    public static string FindRoot(string startDirectory, string folderName = "games")
    {
        for (var d = new DirectoryInfo(startDirectory); d is not null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, folderName))) return Path.Combine(d.FullName, folderName);
        return Path.Combine(startDirectory, folderName);
    }
}
