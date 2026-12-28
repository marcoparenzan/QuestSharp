using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.DependencyInjection;
using RalfAI.Decisions;
using QuestSharp.Adventure.Play;
using QuestSharp.Adventure.Story;
using QuestSharp.Retro;

namespace QuestSharp.UI.Services;

/// <summary>The decision model, when one is configured. Its key stays on the server.</summary>
public sealed record DecisionService(IDecisionClient? Client);

/// <summary>What the browser needs from the server to play a game: files, images, retro drawings and the decision model.</summary>
public static class GameEndpoints
{
    public static IEndpointRouteBuilder MapQuestSharpGames(this IEndpointRouteBuilder app)
    {
        var types = new FileExtensionContentTypeProvider();

        app.MapGet("/config", (QuestSharpOptions options, GameCatalog games, DecisionService decision) =>
            new { Game = options.Game ?? games.Names().FirstOrDefault(), options.Language, options.Graphics, Decision = decision.Client is not null });
        app.MapGet("/games", (GameCatalog games) => games.Names());
        app.MapGet("/games/{name}/files", (string name, GameCatalog games) =>
            games.Folder(name) is { } folder ? Results.Ok(GameFiles.FromDirectory(folder).All) : Results.NotFound());

        app.MapGet("/games/{name}/assets/{**path}", (string name, string path, GameCatalog games) =>
        {
            if (games.Folder(name) is not { } folder || string.IsNullOrWhiteSpace(path)) return Results.NotFound();
            Stream? stream;
            try { stream = new DirectoryStorySource(folder).OpenRead("assets/" + path); }
            catch (UnauthorizedAccessException) { return Results.NotFound(); }
            if (stream is null) return Results.NotFound();
            if (!types.TryGetContentType(path, out var type)) type = "application/octet-stream";
            return Results.Stream(stream, type);
        });

        // the retro looks are drawn here: Screen9 runs in the browser too, but takes seconds per scene there
        app.MapPost("/games/{name}/render/{look}", async (string name, string look, SceneSnapshot scene, GameCatalog games, RetroCache cache) =>
        {
            if (games.Folder(name) is not { } folder || Graphics.Normalize(look) == Graphics.Hd) return Results.NotFound();
            var renderer = cache.For(folder);
            var mode = Graphics.Normalize(look) == Graphics.Vga ? RetroMode.Vga256 : RetroMode.Ega16;
            try { return Results.Ok(await Task.Run(() => renderer.Render(scene, mode))); }
            catch (UnauthorizedAccessException) { return Results.NotFound(); }
        });

        // Forwards the typed questions to the decision model. There is no authentication: meant for local use.
        app.MapPost("/decide", async (DecisionRequest request, DecisionService decision, CancellationToken ct) =>
        {
            if (decision.Client is not { } client) return Results.NotFound();
            var state = request.State is JsonElement { ValueKind: JsonValueKind.String } text ? text.GetString()! : request.State;
            return Results.Ok(await client.DecideAsync(request with { State = state }, ct));
        });
        return app;
    }
}

/// <summary>One retro renderer (and its decoded images) per game folder.</summary>
public sealed class RetroCache
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, RetroRenderer> renderers = new(StringComparer.OrdinalIgnoreCase);
    public RetroRenderer For(string folder) => renderers.GetOrAdd(folder, f => new RetroRenderer(new DirectoryStorySource(f)));
}
