using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace QuestSharp;

/// <summary>The content of <c>game.yaml</c>.</summary>
public sealed class GameInfo
{
    public string Title { get; set; } = "";
    public string Intro { get; set; } = "";
    /// <summary>Id of the first room.</summary>
    public string Start { get; set; } = "";
}

/// <summary>The kinds of room. <c>rooms/{id}/room.yaml</c> names one with <c>type:</c>.</summary>
public static class RoomTypes
{
    /// <summary>An illustrated scene played with typed commands, declared in <c>room.bas</c>.</summary>
    public const string Scene = "scene";
    /// <summary>A fixed screen to move and jump in, described by <c>room.yaml</c>.</summary>
    public const string Platform = "platform";
}

/// <summary>What the player carries and what has happened: the same object for every room of a play-through.</summary>
public sealed class SharedState
{
    /// <summary>Item ids, in the order they were taken.</summary>
    public List<string> Inventory { get; } = [];
    public HashSet<string> Flags { get; } = new(StringComparer.OrdinalIgnoreCase);
}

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
