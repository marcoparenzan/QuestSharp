using System.Reflection;

/// <summary>Where the repository is, as recorded by the build (see tests/Directory.Build.props).</summary>
internal static class RepositoryPaths
{
    public static string Story(string name) => Path.Combine(Root, "stories", name);

    public static string Game(string name) => Path.Combine(Root, "games", name);

    private static string Root => typeof(RepositoryPaths).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(a => a.Key == "RepositoryRoot").Value!;
}
