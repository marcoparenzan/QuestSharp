using QuestSharp.Platform;
using QuestSharp.Player.Components;
using QuestSharp.UI.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents().AddInteractiveWebAssemblyComponents();
// platform games (folder games/): the server only hands out their text files, the game runs in the browser
var games = new GameCatalog(builder.Configuration["QuestSharp:GamesRoot"] ?? GameCatalog.FindRoot(builder.Environment.ContentRootPath));
// catalog of stories, parser (Microsoft-Decision-1 through RalfAI, local rules as fallback), session factory
builder.Services.AddQuestSharp(builder.Configuration, builder.Environment.ContentRootPath);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();
app.MapStaticAssets();
app.MapStoryAssets();   // GET /stories/{story}/assets/{path}: the images of the story
app.MapGet("/games", () => games.Names());
app.MapGet("/games/{name}/files", (string name) =>
    games.Folder(name) is { } folder ? Results.Ok(GameFiles.FromDirectory(folder).All) : Results.NotFound());
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(QuestSharp.Player.Client._Imports).Assembly);

app.Run();
