using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RalfAI.Decisions;
using RalfAI.Providers;
using QuestSharp.Adventure.Parsing;

namespace QuestSharp.UI.Services;

/// <summary>Section <c>QuestSharp</c> of the configuration.</summary>
public sealed class QuestSharpOptions
{
    public const string Section = "QuestSharp";

    /// <summary>Folder that contains the games (one sub-folder each). Default: the nearest <c>games</c> folder going up from the app.</summary>
    public string? GamesRoot { get; set; }
    /// <summary>The game the Player opens at <c>/</c> (a folder of games/). Default: the first one found.</summary>
    public string? Game { get; set; }
    /// <summary>Optional path of a Ralf-style config.json: only its AzureAIFoundry group is read, to reach Microsoft-Decision-1.</summary>
    public string? RalfConfigFile { get; set; }
    /// <summary>Language of the texts and of what the player types: "en" (default), "it", or any code with a <c>lang/{code}.bas</c> or <c>.yaml</c> in the game.</summary>
    public string Language { get; set; } = "en";
    /// <summary>Look of the scenes: <c>hd</c> (default), <c>vga</c> (256 colours) or <c>ega</c> (16 colours). The Player also accepts <c>?gfx=vga</c>.</summary>
    public string Graphics { get; set; } = "hd";
}

public static class QuestSharpServiceExtensions
{
    /// <summary>Registers the games catalog, the decision model, the parser and the retro renderers.</summary>
    public static IServiceCollection AddQuestSharp(this IServiceCollection services, IConfiguration config, string contentRoot)
    {
        var options = new QuestSharpOptions();
        config.GetSection(QuestSharpOptions.Section).Bind(options);
        services.AddSingleton(options);

        var root = options.GamesRoot ?? GameCatalog.FindRoot(contentRoot);
        services.AddSingleton(new GameCatalog(root));
        services.AddSingleton<RetroCache>();
        services.AddSingleton(sp => new DecisionService(TryCreateDecisionClient(config, options, sp.GetRequiredService<ILoggerFactory>().CreateLogger("QuestSharp.Decision"))));

        services.AddSingleton<IGameParser>(sp =>
        {
            var log = sp.GetRequiredService<ILoggerFactory>();
            IGameParser? primary = null;
            var client = sp.GetRequiredService<DecisionService>().Client;
            if (client is not null) primary = new DecisionParser(client, log.CreateLogger<DecisionParser>());
            return new FallbackParser(primary, new LocalParser(), log.CreateLogger<FallbackParser>());
        });
        return services;
    }

    // The decision model is optional: without credentials the game plays with the local parser.
    private static IDecisionClient? TryCreateDecisionClient(IConfiguration config, QuestSharpOptions options, ILogger log)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(options.RalfConfigFile) && File.Exists(options.RalfConfigFile))
                return DecisionClientFactory.CreateFromConfigFile(options.RalfConfigFile);
            if (!string.IsNullOrWhiteSpace(config["AzureAIFoundry:Endpoint"]) && !string.IsNullOrWhiteSpace(config["AzureAIFoundry:ApiKey"]))
                return DecisionClientFactory.Create(config);
        }
        catch (Exception ex)
        {
            log.LogWarning("Decision model not configured ({Reason}); using the local parser.", ex.Message);
        }
        log.LogInformation("No decision model configured: using the local parser.");
        return null;
    }
}
