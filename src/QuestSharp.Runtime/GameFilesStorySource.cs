using QuestSharp.Adventure.Story;

namespace QuestSharp.Runtime;

/// <summary>The scene engine's view of a game folder held in memory. Images are not here: the views load them by URL.</summary>
public sealed class GameFilesStorySource(string name, GameFiles files) : IStorySource
{
    public string Name => name;
    public bool Exists(string path) => files[path] is not null;
    public string ReadText(string path) => files[path] ?? throw new FileNotFoundException(path);
    public IEnumerable<string> ListFiles() => files.All.Keys;
    public Stream? OpenRead(string path) => files[path] is { } t ? new MemoryStream(System.Text.Encoding.UTF8.GetBytes(t)) : null;
}
